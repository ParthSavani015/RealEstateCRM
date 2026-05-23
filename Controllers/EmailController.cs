using Microsoft.AspNetCore.Mvc;
using Real_Estate.Classes;
using Real_Estate.Models;
using System.Text.Json;

namespace Real_Estate.Controllers
{
    public class EmailController : BaseController
    {
        private readonly ClsEmail _clsEmail;

        public EmailController(IConfiguration configuration) : base(configuration)
        {
            _clsEmail = new ClsEmail(_connectionString);
        }

        // ─────────────────────────────────────────────────────────
        //  EMAIL DASHBOARD
        // ─────────────────────────────────────────────────────────

        public IActionResult Index()
        {
            var model = new EmailPageViewModel
            {
                Templates = _clsEmail.GetAllTemplates(),
                Logs = _clsEmail.GetEmailLogs(50),
                Queue = _clsEmail.GetPendingEmails(20),
                Settings = _clsEmail.GetEmailSettings()
            };
            return View(model);
        }

        // ─────────────────────────────────────────────────────────
        //  EMAIL TEMPLATES
        // ─────────────────────────────────────────────────────────

        public IActionResult Templates()
        {
            var templates = _clsEmail.GetAllTemplates();
            return View(templates);
        }

        [HttpGet]
        public IActionResult GetTemplate(int id)
        {
            var template = _clsEmail.GetTemplateById(id);
            if (template == null)
                return Json(new ResponseModel { Status = false, Message = "Template not found!" });

            return Json(new ResponseModel { Status = true, Data = template });
        }

        [HttpPost]
        public IActionResult SaveTemplate([FromBody] EmailTemplateModel model)
        {
            try
            {
                var result = _clsEmail.SaveTemplate(model);
                return Json(new ResponseModel 
                { 
                    Status = result > 0, 
                    Message = model.Id > 0 ? "Template updated successfully!" : "Template created successfully!",
                    Data = result
                });
            }
            catch (Exception ex)
            {
                return Json(new ResponseModel { Status = false, Message = "Error: " + ex.Message });
            }
        }

        [HttpPost]
        public IActionResult DeleteTemplate([FromBody] JsonElement payload)
        {
            try
            {
                int id = payload.GetProperty("id").GetInt32();
                var result = _clsEmail.DeleteTemplate(id);
                return Json(new ResponseModel 
                { 
                    Status = result, 
                    Message = result ? "Template deleted successfully!" : "Failed to delete template!"
                });
            }
            catch (Exception ex)
            {
                return Json(new ResponseModel { Status = false, Message = "Error: " + ex.Message });
            }
        }

        // ─────────────────────────────────────────────────────────
        //  EMAIL SETTINGS
        // ─────────────────────────────────────────────────────────

        public IActionResult Settings()
        {
            var settings = _clsEmail.GetEmailSettings();
            return View(settings ?? new EmailSettingsModel());
        }

        [HttpPost]
        public IActionResult SaveSettings([FromBody] EmailSettingsModel model)
        {
            try
            {
                model.CompanyId = SessionCompanyId;
                var result = _clsEmail.SaveEmailSettings(model);
                
                // For UPDATE (Id > 0), result is rows affected. MySQL returns 0 if data is identical.
                // We consider success if no exception occurred and it was either an insert (>0) or an update (>=0).
                bool isSuccess = model.Id > 0 ? result >= 0 : result > 0;

                return Json(new ResponseModel 
                { 
                    Status = isSuccess, 
                    Message = isSuccess ? "Settings saved successfully!" : "Failed to save settings."
                });
            }
            catch (Exception ex)
            {
                return Json(new ResponseModel { Status = false, Message = "Error: " + ex.Message });
            }
        }

        [HttpPost]
        public IActionResult TestConnection([FromBody] EmailSettingsModel model)
        {
            try
            {
                if (model == null)
                    return Json(new ResponseModel { Status = false, Message = "Invalid settings provided!" });

                // Try to use the provided settings first, fallback to DB if only partial data sent
                var testSent = _clsEmail.SendEmailWithSettings(
                    model.FromEmail ?? model.Username ?? "test@example.com", 
                    "Test Email - Real Estate System", 
                    "<h3>Connection Test</h3><p>Your SMTP configuration is working correctly!</p>",
                    model);

                return Json(new ResponseModel 
                { 
                    Status = testSent, 
                    Message = testSent ? "Test email sent successfully!" : "Failed to send test email. Check logs for details."
                });
            }
            catch (Exception ex)
            {
                return Json(new ResponseModel { Status = false, Message = "Error: " + ex.Message });
            }
        }

        // ─────────────────────────────────────────────────────────
        //  EMAIL LOGS
        // ─────────────────────────────────────────────────────────

        public IActionResult Logs()
        {
            var logs = _clsEmail.GetEmailLogs(100);
            return View(logs);
        }

        // ─────────────────────────────────────────────────────────
        //  SEND EMAIL
        // ─────────────────────────────────────────────────────────

        [HttpPost]
        public IActionResult SendEmail([FromBody] SendEmailRequest request)
        {
            try
            {
                bool result;
                
                if (request.TemplateId.HasValue && request.TemplateData != null)
                {
                    var template = _clsEmail.GetTemplateById(request.TemplateId.Value);
                    if (template == null)
                        return Json(new ResponseModel { Status = false, Message = "Template not found!" });

                    result = _clsEmail.SendEmailWithTemplate(request.ToEmail, template.TemplateName, request.TemplateData);
                }
                else
                {
                    result = _clsEmail.SendEmail(request.ToEmail, request.Subject, request.Body);
                }

                return Json(new ResponseModel 
                { 
                    Status = result, 
                    Message = result ? "Email sent successfully!" : "Failed to send email. Check logs for details."
                });
            }
            catch (Exception ex)
            {
                return Json(new ResponseModel { Status = false, Message = "Error: " + ex.Message });
            }
        }

        [HttpPost]
        public IActionResult QueueEmail([FromBody] SendEmailRequest request)
        {
            try
            {
                if (!request.TemplateId.HasValue || request.TemplateData == null)
                    return Json(new ResponseModel { Status = false, Message = "Template and template data are required for queue!" });

                var template = _clsEmail.GetTemplateById(request.TemplateId.Value);
                if (template == null)
                    return Json(new ResponseModel { Status = false, Message = "Template not found!" });

                var payload = JsonSerializer.Serialize(request.TemplateData);
                _clsEmail.AddToQueue(request.ToEmail, request.TemplateId, payload);

                return Json(new ResponseModel 
                { 
                    Status = true, 
                    Message = "Email queued successfully!"
                });
            }
            catch (Exception ex)
            {
                return Json(new ResponseModel { Status = false, Message = "Error: " + ex.Message });
            }
        }
    }
}
