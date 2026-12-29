using JETFTAX.Infrastructure;
using Service.EnumTax;
using Service.Models.AiAssistant;
using Service.Services;
using Service.Services.AiAssistant;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    /// <summary>
    /// 右下角 AI 助手對話框的後端。
    /// </summary>
    public class AiAssistantController : BaseController
    {
        private readonly AiAssistantService _aiAssistantService;
        private readonly ICurrentUser _currentUser;

        public AiAssistantController(AiAssistantService aiAssistantService, ICurrentUser currentUser)
        {
            _aiAssistantService = aiAssistantService;
            _currentUser = currentUser;
        }

        /// <summary>
        /// 回答一次提問。前端送出完整對話紀錄，最後一則為本次提問。
        /// </summary>
        [HttpPost]
        [UserAuthorize(Authority.AiAssistant)]
        public async Task<JsonResult> Chat([LogMask] List<AiChatMessage> messages)
        {
            // 權限以登入時載入 Session 的資料為準，與左側選單相同。
            var permissions = new AiUserPermissions(_currentUser.Authorities, _currentUser.Partners);
            var result = await _aiAssistantService.ChatAsync(messages, _currentUser.UserId, permissions, RequestAborted);
            return Json(result);
        }
    }
}
