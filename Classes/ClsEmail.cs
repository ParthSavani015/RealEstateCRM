using Real_Estate.Classes;
using Real_Estate.Models;
using System.Data;
using System.Text.Json;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace Real_Estate.Classes
{
    public class ClsEmail
    {
        private readonly MySQLDB _db;

        public ClsEmail(string connectionString)
        {
            _db = new MySQLDB(connectionString);
        }

        #region Email Templates

        public List<EmailTemplateModel> GetAllTemplates()
        {
            var templates = new List<EmailTemplateModel>();
            string query = "SELECT * FROM email_templates WHERE IsActive = 1 ORDER BY TemplateName";
            var dt = _db.GetData(query);

            foreach (DataRow row in dt.Rows)
            {
                templates.Add(new EmailTemplateModel
                {
                    Id = Convert.ToInt32(row["Id"]),
                    TemplateName = row["TemplateName"].ToString() ?? string.Empty,
                    Subject = row["Subject"].ToString() ?? string.Empty,
                    Body = row["Body"].ToString() ?? string.Empty,
                    IsActive = Convert.ToInt32(row["IsActive"]) == 1,
                    DOC = Convert.ToDateTime(row["DOC"]),
                    DOM = Convert.ToDateTime(row["DOM"])
                });
            }
            return templates;
        }

        public EmailTemplateModel? GetTemplateById(int id)
        {
            string query = "SELECT * FROM email_templates WHERE Id = @Id AND IsActive = 1";
            var parameters = new Dictionary<string, object> { { "@Id", id } };
            var dt = _db.GetData(query, parameters);

            if (dt.Rows.Count == 0) return null;

            var row = dt.Rows[0];
            return new EmailTemplateModel
            {
                Id = Convert.ToInt32(row["Id"]),
                TemplateName = row["TemplateName"].ToString() ?? string.Empty,
                Subject = row["Subject"].ToString() ?? string.Empty,
                Body = row["Body"].ToString() ?? string.Empty,
                IsActive = Convert.ToInt32(row["IsActive"]) == 1,
                DOC = Convert.ToDateTime(row["DOC"]),
                DOM = Convert.ToDateTime(row["DOM"])
            };
        }

        public EmailTemplateModel? GetTemplateByName(string templateName)
        {
            string query = "SELECT * FROM email_templates WHERE TemplateName = @TemplateName AND IsActive = 1";
            var parameters = new Dictionary<string, object> { { "@TemplateName", templateName } };
            var dt = _db.GetData(query, parameters);

            if (dt.Rows.Count == 0) return null;

            var row = dt.Rows[0];
            return new EmailTemplateModel
            {
                Id = Convert.ToInt32(row["Id"]),
                TemplateName = row["TemplateName"].ToString() ?? string.Empty,
                Subject = row["Subject"].ToString() ?? string.Empty,
                Body = row["Body"].ToString() ?? string.Empty,
                IsActive = Convert.ToInt32(row["IsActive"]) == 1,
                DOC = Convert.ToDateTime(row["DOC"]),
                DOM = Convert.ToDateTime(row["DOM"])
            };
        }

        public int SaveTemplate(EmailTemplateModel template)
        {
            if (template.Id > 0)
            {
                string query = @"UPDATE email_templates SET 
                    TemplateName = @TemplateName, 
                    Subject = @Subject, 
                    Body = @Body, 
                    IsActive = @IsActive, 
                    DOM = CURRENT_TIMESTAMP 
                    WHERE Id = @Id";

                var parameters = new Dictionary<string, object>
                {
                    { "@Id", template.Id },
                    { "@TemplateName", template.TemplateName },
                    { "@Subject", template.Subject },
                    { "@Body", template.Body },
                    { "@IsActive", template.IsActive ? 1 : 0 }
                };

                return _db.ExecuteQuery(query, parameters);
            }
            else
            {
                string query = @"INSERT INTO email_templates (TemplateName, Subject, Body, IsActive, DOC, DOM) 
                    VALUES (@TemplateName, @Subject, @Body, @IsActive, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP)";

                var parameters = new Dictionary<string, object>
                {
                    { "@TemplateName", template.TemplateName },
                    { "@Subject", template.Subject },
                    { "@Body", template.Body },
                    { "@IsActive", template.IsActive ? 1 : 0 }
                };

                return (int)_db.ExecuteInsert(query, parameters);
            }
        }

        public bool DeleteTemplate(int id)
        {
            string query = "UPDATE email_templates SET IsActive = 0, DOM = CURRENT_TIMESTAMP WHERE Id = @Id";
            var parameters = new Dictionary<string, object> { { "@Id", id } };
            return _db.ExecuteQuery(query, parameters) > 0;
        }

        #endregion

        #region Email Settings

        public EmailSettingsModel? GetEmailSettings()
        {
            string query = "SELECT * FROM email_settings WHERE IsActive = 1 LIMIT 1";
            var dt = _db.GetData(query);

            if (dt.Rows.Count == 0) return null;

            var row = dt.Rows[0];
            return new EmailSettingsModel
            {
                Id = Convert.ToInt32(row["Id"]),
                FromEmail = row["FromEmail"]?.ToString(),
                DisplayName = row["DisplayName"]?.ToString(),
                Host = row["Host"]?.ToString(),
                Port = row["Port"]?.ToString(),
                Username = row["Username"]?.ToString(),
                Password = row["Password"]?.ToString(),
                EnableSSL = Convert.ToInt32(row["EnableSSL"]) == 1,
                IsActive = Convert.ToInt32(row["IsActive"]) == 1,
                DOC = Convert.ToDateTime(row["DOC"])
            };
        }

        public int SaveEmailSettings(EmailSettingsModel settings)
        {
            if (settings.Id > 0)
            {
                string query = @"UPDATE email_settings SET 
                    FromEmail = @FromEmail, 
                    DisplayName = @DisplayName, 
                    Host = @Host, 
                    Port = @Port, 
                    Username = @Username, 
                    Password = @Password, 
                    EnableSSL = @EnableSSL, 
                    IsActive = @IsActive 
                    WHERE Id = @Id";

                var parameters = new Dictionary<string, object>
                {
                    { "@Id", settings.Id },
                    { "@FromEmail", settings.FromEmail ?? (object)DBNull.Value },
                    { "@DisplayName", settings.DisplayName ?? (object)DBNull.Value },
                    { "@Host", settings.Host ?? (object)DBNull.Value },
                    { "@Port", settings.Port ?? (object)DBNull.Value },
                    { "@Username", settings.Username ?? (object)DBNull.Value },
                    { "@Password", settings.Password ?? (object)DBNull.Value },
                    { "@EnableSSL", settings.EnableSSL ? 1 : 0 },
                    { "@IsActive", settings.IsActive ? 1 : 0 }
                };

                return _db.ExecuteQuery(query, parameters);
            }
            else
            {
                string query = @"INSERT INTO email_settings (FromEmail, DisplayName, Host, Port, Username, Password, EnableSSL, IsActive, DOC) 
                    VALUES (@FromEmail, @DisplayName, @Host, @Port, @Username, @Password, @EnableSSL, @IsActive, CURRENT_TIMESTAMP)";

                var parameters = new Dictionary<string, object>
                {
                    { "@FromEmail", settings.FromEmail ?? (object)DBNull.Value },
                    { "@DisplayName", settings.DisplayName ?? (object)DBNull.Value },
                    { "@Host", settings.Host ?? (object)DBNull.Value },
                    { "@Port", settings.Port ?? (object)DBNull.Value },
                    { "@Username", settings.Username ?? (object)DBNull.Value },
                    { "@Password", settings.Password ?? (object)DBNull.Value },
                    { "@EnableSSL", settings.EnableSSL ? 1 : 0 },
                    { "@IsActive", settings.IsActive ? 1 : 0 }
                };

                return (int)_db.ExecuteInsert(query, parameters);
            }
        }

        #endregion

        #region Email Queue

        public int AddToQueue(string toEmail, int? templateId, string? payload, DateTime? sendAt = null)
        {
            string query = @"INSERT INTO email_queue (ToEmail, TemplateId, Payload, StatusId, DOC, SendAt, IsDelete) 
                VALUES (@ToEmail, @TemplateId, @Payload, @StatusId, CURRENT_TIMESTAMP, @SendAt, 0)";

            var parameters = new Dictionary<string, object>
            {
                { "@ToEmail", toEmail },
                { "@TemplateId", templateId ?? (object)DBNull.Value },
                { "@Payload", payload ?? (object)DBNull.Value },
                { "@StatusId", 1 }, // Pending status
                { "@SendAt", sendAt ?? DateTime.Now }
            };

            return (int)_db.ExecuteInsert(query, parameters);
        }

        public List<EmailQueueModel> GetPendingEmails(int limit = 10)
        {
            var emails = new List<EmailQueueModel>();
            string query = @"SELECT eq.*, et.TemplateName, esm.StatusName 
                FROM email_queue eq 
                LEFT JOIN email_templates et ON eq.TemplateId = et.Id 
                LEFT JOIN email_status_master esm ON eq.StatusId = esm.Id 
                WHERE eq.StatusId = 1 AND eq.IsDelete = 0 AND eq.SendAt <= CURRENT_TIMESTAMP 
                ORDER BY eq.DOC 
                LIMIT @Limit";

            var parameters = new Dictionary<string, object> { { "@Limit", limit } };
            var dt = _db.GetData(query, parameters);

            foreach (DataRow row in dt.Rows)
            {
                emails.Add(new EmailQueueModel
                {
                    Id = Convert.ToInt32(row["Id"]),
                    ToEmail = row["ToEmail"].ToString() ?? string.Empty,
                    TemplateId = row["TemplateId"] == DBNull.Value ? null : Convert.ToInt32(row["TemplateId"]),
                    Payload = row["Payload"].ToString(),
                    StatusId = row["StatusId"] == DBNull.Value ? null : Convert.ToInt32(row["StatusId"]),
                    DOC = Convert.ToDateTime(row["DOC"]),
                    SendAt = Convert.ToDateTime(row["SendAt"]),
                    IsDelete = Convert.ToInt32(row["IsDelete"]) == 1,
                    TemplateName = row["TemplateName"]?.ToString(),
                    StatusName = row["StatusName"]?.ToString()
                });
            }
            return emails;
        }

        public bool UpdateQueueStatus(int queueId, int statusId, bool isDelete = false)
        {
            string query = "UPDATE email_queue SET StatusId = @StatusId, IsDelete = @IsDelete WHERE Id = @Id";
            var parameters = new Dictionary<string, object>
            {
                { "@Id", queueId },
                { "@StatusId", statusId },
                { "@IsDelete", isDelete ? 1 : 0 }
            };
            return _db.ExecuteQuery(query, parameters) > 0;
        }

        #endregion

        #region Email Logs

        public void LogEmail(string toEmail, string subject, string body, int statusId, string? errorMessage = null)
        {
            string query = @"INSERT INTO email_logs (ToEmail, Subject, Body, EmailStatusId, ErrorMessage, SentAt, DOC) 
                VALUES (@ToEmail, @Subject, @Body, @EmailStatusId, @ErrorMessage, @SentAt, CURRENT_TIMESTAMP)";

            var parameters = new Dictionary<string, object>
            {
                { "@ToEmail", toEmail },
                { "@Subject", subject },
                { "@Body", body },
                { "@EmailStatusId", statusId },
                { "@ErrorMessage", errorMessage ?? (object)DBNull.Value },
                { "@SentAt", statusId == 2 ? DateTime.Now : (object)DBNull.Value }
            };

            _db.ExecuteQuery(query, parameters);
        }

        public List<EmailLogModel> GetEmailLogs(int limit = 100)
        {
            var logs = new List<EmailLogModel>();
            string query = @"SELECT el.*, esm.StatusName 
                FROM email_logs el 
                LEFT JOIN email_status_master esm ON el.EmailStatusId = esm.Id 
                ORDER BY el.DOC DESC 
                LIMIT @Limit";

            var parameters = new Dictionary<string, object> { { "@Limit", limit } };
            var dt = _db.GetData(query, parameters);

            foreach (DataRow row in dt.Rows)
            {
                logs.Add(new EmailLogModel
                {
                    Id = Convert.ToInt32(row["Id"]),
                    ToEmail = row["ToEmail"].ToString() ?? string.Empty,
                    Subject = row["Subject"].ToString() ?? string.Empty,
                    Body = row["Body"].ToString() ?? string.Empty,
                    EmailStatusId = row["EmailStatusId"] == DBNull.Value ? null : Convert.ToInt32(row["EmailStatusId"]),
                    ErrorMessage = row["ErrorMessage"].ToString(),
                    SentAt = row["SentAt"] == DBNull.Value ? null : Convert.ToDateTime(row["SentAt"]),
                    DOC = Convert.ToDateTime(row["DOC"]),
                    StatusName = row["StatusName"]?.ToString()
                });
            }
            return logs;
        }

        #endregion

        #region Send Email

        public bool SendEmail(string toEmail, string subject, string body, bool isHtml = true, byte[]? attachment = null, string? attachmentName = null)
        {
            var settings = GetEmailSettings();
            return SendEmailWithSettings(toEmail, subject, body, settings, isHtml, attachment, attachmentName);
        }

        public bool SendEmailWithSettings(string toEmail, string subject, string body, EmailSettingsModel? settings, bool isHtml = true, byte[]? attachment = null, string? attachmentName = null)
        {
            if (string.IsNullOrWhiteSpace(toEmail))
            {
                LogEmail(toEmail ?? "", subject, body, 3, "Recipient email address is empty or invalid.");
                return false;
            }

            if (settings == null)
            {
                LogEmail(toEmail, subject, body, 3, "Email settings not provided or configured.");
                return false;
            }

            if (string.IsNullOrEmpty(settings.Host) || string.IsNullOrEmpty(settings.Username))
            {
                LogEmail(toEmail, subject, body, 3, "SMTP Host or Username is missing in provided settings.");
                return false;
            }

            try
            {
                int port = 587;
                if (!string.IsNullOrEmpty(settings.Port))
                {
                    int.TryParse(settings.Port, out port);
                }

                // Create MimeMessage
                var message = new MimeMessage();
                
                string fromEmail = !string.IsNullOrWhiteSpace(settings.FromEmail) ? settings.FromEmail : settings.Username;
                message.From.Add(new MailboxAddress(settings.DisplayName ?? "Real Estate System", fromEmail));
                message.To.Add(new MailboxAddress("", toEmail));
                message.Subject = subject;

                var bodyBuilder = new BodyBuilder { 
                    HtmlBody = isHtml ? body : null,
                    TextBody = !isHtml ? body : null
                };

                // Add Attachment if provided
                if (attachment != null && !string.IsNullOrEmpty(attachmentName))
                {
                    bodyBuilder.Attachments.Add(attachmentName, attachment);
                }

                message.Body = bodyBuilder.ToMessageBody();

                // Send using MailKit SmtpClient
                using (var client = new SmtpClient())
                {
                    // Timeout (20 seconds)
                    client.Timeout = 20000;

                    // Choose security option based on port
                    SecureSocketOptions options = SecureSocketOptions.Auto;
                    if (port == 465) options = SecureSocketOptions.SslOnConnect;
                    else if (port == 587) options = SecureSocketOptions.StartTls;

                    // Connect and Authenticate
                    client.Connect(settings.Host, port > 0 ? port : 587, options);
                    
                    if (!string.IsNullOrEmpty(settings.Password))
                    {
                        client.Authenticate(settings.Username, settings.Password);
                    }

                    client.Send(message);
                    client.Disconnect(true);
                }

                LogEmail(toEmail, subject, body, 2); // Sent status
                return true;
            }
            catch (AuthenticationException ex)
            {
                LogEmail(toEmail, subject, body, 3, $"Authentication Failed: {ex.Message}. Check your username/password or use an App Password.");
                return false;
            }
            catch (SmtpCommandException ex)
            {
                LogEmail(toEmail, subject, body, 3, $"SMTP Command Error: {ex.Message} (Status Code: {ex.StatusCode})");
                return false;
            }
            catch (SmtpProtocolException ex)
            {
                LogEmail(toEmail, subject, body, 3, $"SMTP Protocol Error: {ex.Message}");
                return false;
            }
            catch (Exception ex)
            {
                string error = ex.Message;
                if (ex.InnerException != null) error += $" | Inner: {ex.InnerException.Message}";
                LogEmail(toEmail, subject, body, 3, $"Email Dispatch Error: {error}");
                return false;
            }
        }

        public bool SendEmailWithTemplate(string toEmail, string templateName, Dictionary<string, string> templateData, byte[]? attachment = null, string? attachmentName = null)
        {
            var template = GetTemplateByName(templateName);
            if (template == null)
            {
                LogEmail(toEmail, "", "", 3, $"Template '{templateName}' not found");
                return false;
            }

            string subject = template.Subject;
            string body = template.Body;

            foreach (var item in templateData)
            {
                subject = subject.Replace($"{{{{{item.Key}}}}}", item.Value);
                body = body.Replace($"{{{{{item.Key}}}}}", item.Value);
            }

            return SendEmail(toEmail, subject, body, true, attachment, attachmentName);
        }

        public bool QueueEmail(string toEmail, string templateName, Dictionary<string, string> templateData, DateTime? sendAt = null)
        {
            var template = GetTemplateByName(templateName);
            if (template == null) return false;

            string payload = JsonSerializer.Serialize(templateData);
            AddToQueue(toEmail, template.Id, payload, sendAt);
            return true;
        }

        #endregion

        #region Email Status

        public List<EmailStatusModel> GetEmailStatuses()
        {
            var statuses = new List<EmailStatusModel>();
            string query = "SELECT * FROM email_status_master WHERE IsActive = 1";
            var dt = _db.GetData(query);

            foreach (DataRow row in dt.Rows)
            {
                statuses.Add(new EmailStatusModel
                {
                    Id = Convert.ToInt32(row["Id"]),
                    StatusName = row["StatusName"].ToString() ?? string.Empty,
                    IsActive = Convert.ToInt32(row["IsActive"]) == 1,
                    DOC = Convert.ToDateTime(row["DOC"])
                });
            }
            return statuses;
        }

        #endregion
    }
}
