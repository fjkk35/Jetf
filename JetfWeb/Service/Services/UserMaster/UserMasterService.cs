using NLog;
using Dapper;
using Service.Models;
using Service.Services.AuthorityGroup;
using Service.Services.UserMaster.Domain;
using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;
using System.Linq;

namespace Service.Services.UserMaster
{
    public class UserMasterService : _BaseService
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly ICurrentUser _currentUser;
        private readonly AuthorityGroupService _authorityGroupService;

        public UserMasterService(
            Service.Data.JetfDbContext jetfDbContext,
            Service.Data.DataCenterDbContext dataCenterDbContext,
            ICurrentUser currentUser,
            AuthorityGroupService authorityGroupService)
            : base(jetfDbContext, dataCenterDbContext)
        {
            _currentUser = currentUser;
            _authorityGroupService = authorityGroupService;
        }

        /// <summary>
        /// 取得所有會員清單
        /// </summary>
        /// <returns>會員清單</returns>
        public List<UserMasterDto> GetUsers(string userId = null, string userName = null, string userStatus = null, int? authorityGroupId = null)
        {
            var normalizedUserId = string.IsNullOrWhiteSpace(userId)
                ? null
                : userId.Trim();
            var normalizedUserName = string.IsNullOrWhiteSpace(userName)
                ? null
                : userName.Trim();
            var normalizedUserStatus = string.IsNullOrWhiteSpace(userStatus)
                ? null
                : userStatus.Trim();

            var sql = @"
                SELECT 
                    u.USER_ID as UserId,
                    u.USER_NAME as UserName,
                    u.USER_STATUS as UserStatus,
                    u.PdtDataType,
                    u.UPD_OPE as UpdOpe,
                    u.UPD_TIME as UpdTime,
                    ag.Id as GroupId,
                    ag.GroupName as GroupName
                FROM [jetf].[dbo].[USER_MASTER] u
                LEFT JOIN [dbo].[UserAuthorityGroup] uag ON u.USER_ID = uag.UserId
                LEFT JOIN [dbo].[AuthorityGroup] ag ON uag.AuthorityGroupId = ag.Id
                WHERE u.USER_ID<>'admin'
                    AND (@UserId IS NULL OR u.USER_ID LIKE '%' + @UserId + '%')
                    AND (@UserName IS NULL OR u.USER_NAME LIKE '%' + @UserName + '%')
                    AND (@UserStatus IS NULL OR u.USER_STATUS = @UserStatus)
                    AND (
                        @AuthorityGroupId IS NULL
                        OR EXISTS (
                            SELECT 1
                            FROM [dbo].[UserAuthorityGroup] filterUag
                            WHERE filterUag.UserId = u.USER_ID
                            AND filterUag.AuthorityGroupId = @AuthorityGroupId
                        )
                        )
                ORDER BY u.USER_ID";

            var userDict = new Dictionary<string, UserMasterDto>();

            conn.Query<UserMasterDto, AuthorityGroupDto, UserMasterDto>(sql,
                (user, group) =>
                {
                    if (!userDict.TryGetValue(user.UserId, out UserMasterDto userEntry))
                    {
                        userEntry = user;
                        userEntry.AuthorityGroups = new List<AuthorityGroupDto>();
                        userDict.Add(user.UserId, userEntry);
                    }

                    if (group != null && group.GroupId > 0)
                    {
                        userEntry.AuthorityGroups.Add(group);
                    }

                    return userEntry;
                },
                new
                {
                    UserId = normalizedUserId,
                    UserName = normalizedUserName,
                    UserStatus = normalizedUserStatus,
                    AuthorityGroupId = authorityGroupId
                },
                splitOn: "GroupId"
            );

            var editableGroups = _authorityGroupService.GetEditableGroupIds();
            foreach (var user in userDict.Values)
            {
                user.HasHiddenGroups = user.AuthorityGroups.RemoveAll(group => !editableGroups.Contains(group.GroupId)) > 0;
            }

            return userDict.Values.ToList();
        }

        /// <summary>
        /// 取得單一會員資料
        /// </summary>
        /// <param name="userId">會員ID</param>
        /// <returns>會員資料</returns>
        public UserMasterEditDto GetUser(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
                return null;

            var userSql = @"
                SELECT 
                    USER_ID as UserId,
                    USER_NAME as UserName,
                    USER_STATUS as UserStatus,
                    PdtDataType
                FROM [jetf].[dbo].[USER_MASTER]
                WHERE USER_ID = @UserId";

            var user = conn.QueryFirstOrDefault<UserMasterEditDto>(userSql, new { UserId = userId });
            
            if (user != null)
            {
                // 取得該會員的權限群組ID列表，不含登入者看不到的群組
                user.AuthorityGroupIds = GetUserGroupIds(userId)
                    .Where(_authorityGroupService.GetEditableGroupIds().Contains)
                    .ToList();
            }

            return user;
        }

        /// <summary>
        /// 取得 PDT 作業地區選項。
        /// </summary>
        public List<string> GetPdtDataTypeOptions()
        {
            const string sql = @"
                SELECT [DataType]
                FROM [jetf].[dbo].[PdtDataType]
                WHERE [DataType] <> ''
                ORDER BY [Sort], [DataType]";

            return conn.Query<string>(sql).ToList();
        }

        /// <summary>
        /// 查詢 PDT 作業地區代碼，供儲存會員資料時驗證。
        /// </summary>
        /// <param name="pdtDataType">表單傳入的地區代碼，可留空。</param>
        /// <param name="transaction">新增或修改會員時使用的資料庫交易。</param>
        /// <returns>資料表中的地區代碼，留空或查無資料時回傳 null。</returns>
        private string GetPdtDataType(string pdtDataType, IDbTransaction transaction)
        {
            if (string.IsNullOrWhiteSpace(pdtDataType))
                return null;

            const string sql = @"
                SELECT TOP (1) [DataType]
                FROM [jetf].[dbo].[PdtDataType]
                WHERE [DataType] = @PdtDataType
                ORDER BY [Sort], [DataType]";

            return conn.QueryFirstOrDefault<string>(sql, new { PdtDataType = pdtDataType }, transaction);
        }

        /// <summary>
        /// 取得權限群組選項，只包含登入者擁有全部權限的群組
        /// </summary>
        /// <returns>權限群組選項清單</returns>
        public List<AuthorityGroupOptionDto> GetAuthorityGroupOptions()
        {
            var sql = @"
                SELECT 
                    Id,
                    GroupName
                FROM [dbo].[AuthorityGroup]
                ORDER BY Id";

            var editableGroups = _authorityGroupService.GetEditableGroupIds();
            return conn.Query<AuthorityGroupOptionDto>(sql)
                .Where(option => editableGroups.Contains(option.Id))
                .ToList();
        }

        /// <summary>
        /// 取得會員所屬的權限群組。
        /// </summary>
        private List<int> GetUserGroupIds(string userId, IDbTransaction transaction = null)
            => conn.Query<int>("SELECT AuthorityGroupId FROM [dbo].[UserAuthorityGroup] WHERE UserId = @UserId", new { UserId = userId }, transaction).ToList();

        /// <summary>
        /// 新增會員
        /// </summary>
        /// <param name="userId">會員ID</param>
        /// <param name="userName">會員名稱</param>
        /// <param name="password">密碼</param>
        /// <param name="userStatus">狀態</param>
        /// <param name="authorityGroupIds">權限群組ID列表</param>
        /// <param name="pdtDataType">PDT 作業地區（選填）</param>
        /// <returns>處理結果</returns>
        public ResponseModel Create(string userId, string userName, string password, string userStatus, List<int> authorityGroupIds, string pdtDataType = null)
        {
            if (string.IsNullOrWhiteSpace(userId))
                return new ResponseModel("請輸入會員ID");

            if (string.IsNullOrWhiteSpace(userName))
                return new ResponseModel("請輸入會員名稱");

            if (string.IsNullOrWhiteSpace(password))
                return new ResponseModel("請輸入密碼");

            try
            {
                var editableGroups = _authorityGroupService.GetEditableGroupIds();
                if (conn.State != ConnectionState.Open)
                    conn.Open();

                using (var transaction = conn.BeginTransaction())
                {
                    try
                    {
                        // 檢查會員ID是否重複
                        var existsCount = conn.ExecuteScalar<int>(
                            "SELECT COUNT(1) FROM [jetf].[dbo].[USER_MASTER] WHERE USER_ID = @UserId",
                            new { UserId = userId },
                            transaction);

                        if (existsCount > 0)
                        {
                            transaction.Rollback();
                            return new ResponseModel("會員ID已存在");
                        }

                        var selectedPdtDataType = GetPdtDataType(pdtDataType, transaction);
                        if (!string.IsNullOrWhiteSpace(pdtDataType) && selectedPdtDataType == null)
                        {
                            transaction.Rollback();
                            return new ResponseModel("請選擇有效的PDT作業地區");
                        }

                        authorityGroupIds = PermissionRules.MergeGroups(editableGroups, Enumerable.Empty<int>(), authorityGroupIds);

                        // 加密密碼
                        var encryptedPassword = AesEncrypt(password);
                        var currentUser = _currentUser.UserId;
                        var currentTime = DateTime.Now;

                        // 新增會員（移除 AuthorityGroupId 欄位）
                        var insertUserSql = @"
                            INSERT INTO [jetf].[dbo].[USER_MASTER]
                            (USER_ID, USER_PASSWORD, USER_NAME, USER_STATUS, PdtDataType, UPD_OPE, UPD_TIME)
                            VALUES (@UserId, @UserPassword, @UserName, @UserStatus, @PdtDataType, @UpdOpe, @UpdTime)";

                        conn.Execute(insertUserSql, new
                        {
                            UserId = userId,
                            UserPassword = encryptedPassword,
                            UserName = userName,
                            UserStatus = userStatus ?? "1",
                            PdtDataType = selectedPdtDataType,
                            UpdOpe = currentUser,
                            UpdTime = currentTime
                        }, transaction);

                        // 建立會員與權限群組的關聯
                        if (authorityGroupIds != null && authorityGroupIds.Any())
                        {
                            var insertGroupSql = @"
                                INSERT INTO [dbo].[UserAuthorityGroup] (UserId, AuthorityGroupId)
                                VALUES (@UserId, @AuthorityGroupId)";

                            foreach (var groupId in authorityGroupIds.Distinct())
                            {
                                conn.Execute(insertGroupSql, new
                                {
                                    UserId = userId,
                                    AuthorityGroupId = groupId
                                }, transaction);
                            }
                        }

                        transaction.Commit();
                        return new ResponseModel() { status = Status.success, msg = "新增成功" };
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "新增會員時發生錯誤");
                return new ResponseModel(ex.Message);
            }
            finally
            {
                if (conn.State == ConnectionState.Open)
                    conn.Close();
            }
        }

        /// <summary>
        /// 更新會員
        /// </summary>
        /// <param name="userId">會員ID</param>
        /// <param name="userName">會員名稱</param>
        /// <param name="userStatus">狀態</param>
        /// <param name="authorityGroupIds">權限群組ID列表</param>
        /// <param name="password">密碼（選填，不填則不更新密碼）</param>
        /// <param name="pdtDataType">PDT 作業地區（留空時清除設定）</param>
        /// <returns>處理結果</returns>
        public ResponseModel Update(string userId, string userName, string userStatus, List<int> authorityGroupIds, string password = null, string pdtDataType = null)
        {
            if (string.IsNullOrWhiteSpace(userId))
                return new ResponseModel("會員ID不能為空");

            if (string.IsNullOrWhiteSpace(userName))
                return new ResponseModel("請輸入會員名稱");

            try
            {
                var editableGroups = _authorityGroupService.GetEditableGroupIds();
                if (conn.State != ConnectionState.Open)
                    conn.Open();

                using (var transaction = conn.BeginTransaction())
                {
                    try
                    {
                        // 檢查會員是否存在
                        var existsUser = conn.ExecuteScalar<int>(
                            "SELECT COUNT(1) FROM [jetf].[dbo].[USER_MASTER] WHERE USER_ID = @UserId",
                            new { UserId = userId },
                            transaction) > 0;

                        if (!existsUser)
                        {
                            transaction.Rollback();
                            return new ResponseModel("會員不存在");
                        }

                        var selectedPdtDataType = GetPdtDataType(pdtDataType, transaction);
                        if (!string.IsNullOrWhiteSpace(pdtDataType) && selectedPdtDataType == null)
                        {
                            transaction.Rollback();
                            return new ResponseModel("請選擇有效的PDT作業地區");
                        }

                        // 登入者看不到的群組，保留會員原本的設定
                        authorityGroupIds = PermissionRules.MergeGroups(editableGroups, GetUserGroupIds(userId, transaction), authorityGroupIds);

                        var currentUser = _currentUser.UserId;
                        var currentTime = DateTime.Now;

                        string updateSql;
                        object parameters;

                        // 根據是否更新密碼決定 SQL（移除 AuthorityGroupId 欄位）
                        if (!string.IsNullOrWhiteSpace(password))
                        {
                            var encryptedPassword = AesEncrypt(password);
                            updateSql = @"
                                UPDATE [jetf].[dbo].[USER_MASTER] 
                                SET USER_PASSWORD = @UserPassword,
                                    USER_NAME = @UserName, 
                                    USER_STATUS = @UserStatus,
                                    PdtDataType = @PdtDataType,
                                    UPD_OPE = @UpdOpe,
                                    UPD_TIME = @UpdTime
                                WHERE USER_ID = @UserId";

                            parameters = new
                            {
                                UserPassword = encryptedPassword,
                                UserName = userName,
                                UserStatus = userStatus,
                                PdtDataType = selectedPdtDataType,
                                UpdOpe = currentUser,
                                UpdTime = currentTime,
                                UserId = userId
                            };
                        }
                        else
                        {
                            updateSql = @"
                                UPDATE [jetf].[dbo].[USER_MASTER] 
                                SET USER_NAME = @UserName, 
                                    USER_STATUS = @UserStatus,
                                    PdtDataType = @PdtDataType,
                                    UPD_OPE = @UpdOpe,
                                    UPD_TIME = @UpdTime
                                WHERE USER_ID = @UserId";

                            parameters = new
                            {
                                UserName = userName,
                                UserStatus = userStatus,
                                PdtDataType = selectedPdtDataType,
                                UpdOpe = currentUser,
                                UpdTime = currentTime,
                                UserId = userId
                            };
                        }

                        conn.Execute(updateSql, parameters, transaction);

                        // 刪除現有的權限群組關聯
                        conn.Execute("DELETE FROM [dbo].[UserAuthorityGroup] WHERE UserId = @UserId", 
                            new { UserId = userId }, transaction);

                        // 重新建立權限群組關聯
                        if (authorityGroupIds != null && authorityGroupIds.Any())
                        {
                            var insertGroupSql = @"
                                INSERT INTO [dbo].[UserAuthorityGroup] (UserId, AuthorityGroupId)
                                VALUES (@UserId, @AuthorityGroupId)";

                            foreach (var groupId in authorityGroupIds.Distinct())
                            {
                                conn.Execute(insertGroupSql, new
                                {
                                    UserId = userId,
                                    AuthorityGroupId = groupId
                                }, transaction);
                            }
                        }

                        transaction.Commit();
                        return new ResponseModel() { status = Status.success, msg = "修改成功" };
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "更新會員時發生錯誤");
                return new ResponseModel(ex.Message);
            }
            finally
            {
                if (conn.State == ConnectionState.Open)
                    conn.Close();
            }
        }
    }
}
