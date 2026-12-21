using Service.EnumTax;
using Service.Models.AiAssistant;
using Service.Services;
using Service.Services.AiAssistant;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Web.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    /// <summary>
    /// 右下角 AI 助手對話框的後端。
    /// </summary>
    public class AiAssistantController : Controller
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
        public async Task<JsonResult> Chat(List<AiChatMessage> messages)
        {
            var result = await _aiAssistantService.ChatAsync(messages, _currentUser.UserId, Response.ClientDisconnectedToken);
            return Json(result);
        }
    }
}
