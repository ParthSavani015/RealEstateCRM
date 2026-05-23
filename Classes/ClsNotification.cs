using Real_Estate.Models;
using System.Data;

namespace Real_Estate.Classes
{
    public class ClsNotification
    {
        private readonly MySQLDB _db;

        public ClsNotification(string connectionString)
        {
            _db = new MySQLDB(connectionString);
        }

        /// <summary>
        /// Get notifications for a specific user (or all for admins)
        /// </summary>
        public List<NotificationModel> GetNotifications(int userId, bool seeAll = false)
        {
            var query = @"SELECT n.Id, n.UserId, n.Title, n.Message, n.TypeId, n.ActionUrl, n.IsRead, n.DOC,
                                 nt.TypeName
                          FROM notification n
                          LEFT JOIN notification_type nt ON n.TypeId = nt.Id";

            if (!seeAll)
            {
                query += " WHERE n.UserId = @UserId OR n.UserId IS NULL";
            }

            query += " ORDER BY n.DOC DESC LIMIT 20";

            var parameters = new Dictionary<string, object> { { "@UserId", userId } };
            var dt = _db.GetData(query, parameters);
            var notifications = new List<NotificationModel>();

            foreach (DataRow row in dt.Rows)
            {
                notifications.Add(new NotificationModel
                {
                    Id = Convert.ToInt32(row["Id"]),
                    UserId = row["UserId"] != DBNull.Value ? Convert.ToInt32(row["UserId"]) : null,
                    Title = row["Title"]?.ToString(),
                    Message = row["Message"]?.ToString(),
                    TypeId = row["TypeId"] != DBNull.Value ? Convert.ToInt32(row["TypeId"]) : null,
                    ActionUrl = row["ActionUrl"]?.ToString(),
                    IsRead = row["IsRead"] != DBNull.Value ? Convert.ToInt32(row["IsRead"]) : 0,
                    DOC = row["DOC"] != DBNull.Value ? Convert.ToDateTime(row["DOC"]) : null,
                    TypeName = row["TypeName"]?.ToString(),
                    TimeAgo = CalculateTimeAgo(row["DOC"] != DBNull.Value ? Convert.ToDateTime(row["DOC"]) : DateTime.Now)
                });
            }

            return notifications;
        }

        /// <summary>
        /// Add a new notification
        /// </summary>
        public ResponseModel AddNotification(NotificationModel model)
        {
            var response = new ResponseModel();
            try
            {
                var query = @"INSERT INTO notification (UserId, Title, Message, TypeId, ActionUrl, IsRead, DOC)
                              VALUES (@UserId, @Title, @Message, @TypeId, @ActionUrl, @IsRead, NOW())";

                var parameters = new Dictionary<string, object>
                {
                    { "@UserId", model.UserId ?? (object)DBNull.Value },
                    { "@Title", model.Title ?? (object)DBNull.Value },
                    { "@Message", model.Message ?? (object)DBNull.Value },
                    { "@TypeId", model.TypeId ?? (object)DBNull.Value },
                    { "@ActionUrl", model.ActionUrl ?? (object)DBNull.Value },
                    { "@IsRead", model.IsRead ?? 0 }
                };

                _db.ExecuteQuery(query, parameters);

                response.Status = true;
                response.Message = "Notification added successfully!";
            }
            catch (Exception ex)
            {
                response.Status = false;
                response.Message = "Error: " + ex.Message;
            }
            return response;
        }

        /// <summary>
        /// Send a notification (convenience method)
        /// </summary>
        public ResponseModel SendNotification(int? userId, string title, string message, int? typeId, string? actionUrl)
        {
            var model = new NotificationModel
            {
                UserId = userId,
                Title = title,
                Message = message,
                TypeId = typeId,
                ActionUrl = actionUrl,
                IsRead = 0
            };
            return AddNotification(model);
        }

        /// <summary>
        /// Mark a notification as read
        /// </summary>
        public ResponseModel MarkAsRead(int id)
        {
            var response = new ResponseModel();
            try
            {
                var query = "UPDATE notification SET IsRead = 1 WHERE Id = @Id";
                var parameters = new Dictionary<string, object> { { "@Id", id } };

                _db.ExecuteQuery(query, parameters);

                response.Status = true;
                response.Message = "Notification marked as read!";
            }
            catch (Exception ex)
            {
                response.Status = false;
                response.Message = "Error: " + ex.Message;
            }
            return response;
        }

        /// <summary>
        /// Mark all notifications as read for a user
        /// </summary>
        public ResponseModel MarkAllAsRead(int userId)
        {
            var response = new ResponseModel();
            try
            {
                var query = "UPDATE notification SET IsRead = 1 WHERE UserId = @UserId OR UserId IS NULL";
                var parameters = new Dictionary<string, object> { { "@UserId", userId } };

                _db.ExecuteQuery(query, parameters);

                response.Status = true;
                response.Message = "All notifications marked as read!";
            }
            catch (Exception ex)
            {
                response.Status = false;
                response.Message = "Error: " + ex.Message;
            }
            return response;
        }

        private string CalculateTimeAgo(DateTime dt)
        {
            var span = DateTime.Now - dt;
            if (span.Days > 365)
            {
                int years = (span.Days / 365);
                if (span.Days % 365 >= 30) years++;
                return $"{years} {(years == 1 ? "year" : "years")} ago";
            }
            if (span.Days > 30)
            {
                int months = (span.Days / 30);
                if (span.Days % 30 >= 7) months++;
                return $"{months} {(months == 1 ? "month" : "months")} ago";
            }
            if (span.Days > 0)
                return $"{span.Days} {(span.Days == 1 ? "day" : "days")} ago";
            if (span.Hours > 0)
                return $"{span.Hours} {(span.Hours == 1 ? "hour" : "hours")} ago";
            if (span.Minutes > 0)
                return $"{span.Minutes} {(span.Minutes == 1 ? "minute" : "minutes")} ago";
            if (span.Seconds > 5)
                return $"{span.Seconds} seconds ago";
            return "just now";
        }
    }
}
