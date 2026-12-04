using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace PlateWise.Web.Notifications
{
    [Authorize]
    public class NotificationHub : Hub
    {
        public const string Path = "/hubs/notifications";

        public const string ReceiveNotificationMethod = "ReceiveNotification";
    }
}
