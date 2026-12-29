using JETFTAX.Tests.Support;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Service.Extensions;
using Service.Services.SystemLog;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace JETFTAX.Tests
{
    /// <summary>用網站實際的動作與參數，確認紀錄中的代號都能換成畫面上的名稱。</summary>
    public class SystemLogValueNamesTests
    {
        /// <summary>
        /// 不需要對照的數字代號：流水號清單，以及 AI 不能查詢的資料表（權限群組、運價）。
        /// </summary>
        private static readonly string[] WithoutNames =
        {
            "authorityGroupId", "AuthorityGroupIds", "CodFeeIds", "ContainerFeeIds", "PriceIds", "ServiceFeeIds", "ShipmentInboundLocationTransfer/Ids"
        };

        /// <summary>名稱像個資，但內容不是姓名、電話、地址或證號的參數。</summary>
        private static readonly string[] NotPersonal = Array.Empty<string>();

        /// <summary>新增列舉參數時，補在 SystemLogValueNames。</summary>
        [Fact]
        public void 列舉參數都有中文名稱()
        {
            var missing = Parameters().Where(item => item.Type.IsEnum)
                .SelectMany(item => Enum.GetValues(item.Type).Cast<Enum>().Select(option => (item.Path, item.Name, Option: option)))
                .Where(item => !IsExpected(SystemLogValueNames.Find(item.Path, item.Name, item.Option.ToString()), item.Option))
                .Select(item => $"{item.Path} {item.Name}={item.Option}").Distinct().ToList();

            Assert.Empty(missing);
        }

        /// <summary>新增代號參數時，補在 SystemLogValueNames；確定不需要名稱才加入 WithoutNames。</summary>
        [Fact]
        public void 數字代號都有名稱或資料表()
        {
            var missing = Parameters().Where(item => !item.Type.IsEnum && item.Type != typeof(string) && Regex.IsMatch(item.Name, "(.Ids?|.No|.?Type)$", RegexOptions.IgnoreCase))
                .Where(item => SystemLogValueNames.FindLookup(item.Path, item.Name) == null && SystemLogValueNames.Find(item.Path, item.Name, "1") == null)
                .Where(item => !WithoutNames.Contains(item.Name, StringComparer.OrdinalIgnoreCase) && !WithoutNames.Contains($"{item.Path.Split('/')[1]}/{item.Name}", StringComparer.OrdinalIgnoreCase))
                .Select(item => $"{item.Path} {item.Name}").Distinct().ToList();

            Assert.Empty(missing);
        }

        /// <summary>參數改名後對照會失效。</summary>
        [Fact]
        public void 對照的參數都存在()
        {
            var names = Parameters().SelectMany(item =>
            {
                var parts = item.Path.Split('/');
                return new[] { item.Name, $"{parts[1]}/{item.Name}", $"{parts[1]}/{parts[2]}/{item.Name}" };
            }).ToHashSet(StringComparer.OrdinalIgnoreCase);

            Assert.Empty(SystemLogValueNames.Keys.Where(key => !names.Contains(key)));
        }

        /// <summary>沒有列在任何知識文件「AI權限」的資料表，AI 查不到名稱。</summary>
        [Fact]
        public void 對照的資料表都開放給AI查詢()
        {
            var documents = string.Join("\n", Directory.GetFiles(Path.Combine(TestSite.Root, "App_Data", "AiKnowledge"), "*.md").Select(File.ReadAllText));

            Assert.Empty(SystemLogValueNames.LookupTables.Where(table => !Regex.IsMatch(documents, $@"{Regex.Escape(table)}(?!\w)")));
        }

        /// <summary>姓名、電話、地址、證號的參數不可提供給 AI；名稱相似但不是個資的才加入 NotPersonal。</summary>
        [Fact]
        public void 個資參數都不提供給AI()
        {
            var missing = Parameters().Where(item => item.Type == typeof(string) && Regex.IsMatch(item.Name, "phone|tel|mobile|addr|importer|recipient|receiver|consignee|sender|contact|person|payer|idno|recid|certid|username|displayname", RegexOptions.IgnoreCase))
                .Where(item => !SystemLogParameters.IsPersonal(item.Name) && !NotPersonal.Contains(item.Name, StringComparer.OrdinalIgnoreCase))
                .Select(item => $"{item.Path} {item.Name}").Distinct().ToList();

            Assert.Empty(missing);
        }

        private static bool IsExpected(string actual, Enum option) => actual != null && (option.ToDescription() == option.ToString() || actual == option.ToDescription());

        private static List<(string Path, string Name, Type Type)> Parameters()
            => TestSite.Services.GetRequiredService<IActionDescriptorCollectionProvider>().ActionDescriptors.Items.OfType<ControllerActionDescriptor>()
                .Where(action => action.ControllerTypeInfo.Assembly == typeof(Program).Assembly)
                .SelectMany(action => action.MethodInfo.GetParameters().SelectMany(parameter => Leaves(parameter.Name, parameter.ParameterType, 0))
                    .Select(leaf => ($"/{action.ControllerName}/{action.ActionName}", leaf.Name, leaf.Type)))
                .Distinct().ToList();

        /// <summary>展開成最內層的欄位，和寫入紀錄的方式一致。</summary>
        private static IEnumerable<(string Name, Type Type)> Leaves(string name, Type type, int depth)
        {
            type = Nullable.GetUnderlyingType(type) ?? type;
            if (type == typeof(string) || type.IsPrimitive || type.IsEnum) return new[] { (name, type) };

            var item = type.GetInterfaces().Append(type).FirstOrDefault(face => face.IsGenericType && face.GetGenericTypeDefinition() == typeof(IEnumerable<>))?.GetGenericArguments()[0];
            if (depth >= 3) return Enumerable.Empty<(string, Type)>();
            if (item != null) return Leaves(name, item, depth + 1);
            return type.Namespace?.StartsWith("Service") == true || type.Namespace?.StartsWith("JETFTAX") == true
                ? type.GetProperties().Where(property => property.GetIndexParameters().Length == 0).SelectMany(property => Leaves(property.Name, property.PropertyType, depth + 1))
                : Enumerable.Empty<(string, Type)>();
        }
    }
}
