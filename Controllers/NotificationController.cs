using Microsoft.AspNetCore.Mvc;
using Real_Estate.Classes;
using Real_Estate.Models;
using System.Security.Claims;

namespace Real_Estate.Controllers
{
    public class NotificationController : BaseController
    {
        private readonly ClsNotification _clsNotification;

        public NotificationController(IConfiguration configuration) : base(configuration)
        {
            _clsNotification = new ClsNotification(_connectionString);
        }

        public IActionResult GetNotifications()
        {
            int userId = SessionUserId;
            bool seeAll = SessionRoleIds.Contains(1) || SessionRoleIds.Contains(2);
            
            var notifications = _clsNotification.GetNotifications(userId, seeAll);
            
            return PartialView("_NotificationList", notifications);
        }

        /// <summary>
        /// Mark a notification as read
        /// </summary>
        [HttpPost]
        public IActionResult MarkAsRead(int id)
        {
            var response = _clsNotification.MarkAsRead(id);
            return Json(response);
        }

        /// <summary>
        /// Mark all notifications as read for the logged-in user
        /// </summary>
        [HttpPost]
        public IActionResult MarkAllAsRead()
        {
            int userId = SessionUserId;
            var response = _clsNotification.MarkAllAsRead(userId);
            return Json(response);
        }
    }
}
