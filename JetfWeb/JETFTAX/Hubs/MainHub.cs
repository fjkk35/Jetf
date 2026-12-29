using Microsoft.AspNetCore.SignalR;
using Service.Services.ShipmentInboundProcess.Domain;
using System.Threading.Tasks;

namespace JETFTAX.Hubs
{
    /// <summary>
    /// 全站共用的 SignalR Hub。
    /// </summary>
    public interface IMainHubClient
    {
        /// <summary>
        /// 通知貨件回倉處理列表中的單筆資料已更新。
        /// 前端對應事件名稱為 ShipmentInboundProcessRowUpdated。
        /// </summary>
        /// <param name="model">最新的貨件回倉處理資料列。</param>
        Task ShipmentInboundProcessRowUpdated(ShipmentInboundProcessModel model);
    }

    /// <summary>
    /// 全站共用的 SignalR Hub。
    /// </summary>
    public class MainHub : Hub<IMainHubClient>
    {
    }

    /// <summary>
    /// MainHub 的通知發送器。
    /// </summary>
    public sealed class MainHubNotifier
    {
        private readonly IHubContext<MainHub, IMainHubClient> _hub;

        public MainHubNotifier(IHubContext<MainHub, IMainHubClient> hub)
        {
            _hub = hub;
        }

        /// <summary>
        /// 廣播貨件回倉處理列表的單筆資料更新通知。不等待送達，通知失敗也不影響存檔。
        /// </summary>
        /// <param name="model">最新的貨件回倉處理資料列。</param>
        public void BroadcastRowUpdated(ShipmentInboundProcessModel model)
        {
            if (model != null) _ = _hub.Clients.All.ShipmentInboundProcessRowUpdated(model);
        }
    }
}
