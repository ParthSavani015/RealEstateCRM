using Real_Estate.Models;
using System.Text.Json;

namespace Real_Estate.Classes
{
    public class EmailQueueService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly IConfiguration _configuration;
        private readonly ILogger<EmailQueueService> _logger;
        private readonly string _connectionString;

        public EmailQueueService(
            IServiceProvider serviceProvider,
            IConfiguration configuration,
            ILogger<EmailQueueService> logger)
        {
            _serviceProvider = serviceProvider;
            _configuration = configuration;
            _logger = logger;
            _connectionString = _configuration.GetConnectionString("DefaultConnection")!;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Email Queue Service started at {time}", DateTime.Now);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await ProcessEmailQueue();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing email queue");
                }

                // Wait 30 seconds before checking again
                await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
            }

            _logger.LogInformation("Email Queue Service stopped at {time}", DateTime.Now);
        }

        private async Task ProcessEmailQueue()
        {
            var clsEmail = new ClsEmail(_connectionString);
            
            // Get pending emails (limit 10 at a time)
            var pendingEmails = clsEmail.GetPendingEmails(10);

            if (pendingEmails.Count == 0)
                return;

            _logger.LogInformation("Processing {count} pending emails", pendingEmails.Count);

            foreach (var email in pendingEmails)
            {
                try
                {
                    // Mark as processing (StatusId = 4 - Processing)
                    clsEmail.UpdateQueueStatus(email.Id, 4);

                    string subject = string.Empty;
                    string body = string.Empty;

                    if (email.TemplateId.HasValue)
                    {
                        var template = clsEmail.GetTemplateById(email.TemplateId.Value);
                        if (template != null)
                        {
                            subject = template.Subject;
                            body = template.Body;

                            // Replace template variables
                            if (!string.IsNullOrEmpty(email.Payload))
                            {
                                var templateData = JsonSerializer.Deserialize<Dictionary<string, string>>(email.Payload);
                                if (templateData != null)
                                {
                                    foreach (var item in templateData)
                                    {
                                        subject = subject.Replace($"{{{{{item.Key}}}}}", item.Value);
                                        body = body.Replace($"{{{{{item.Key}}}}}", item.Value);
                                    }
                                }
                            }
                        }
                    }

                    // Send the email
                    var result = clsEmail.SendEmail(email.ToEmail, subject, body, true);

                    if (result)
                    {
                        // Mark as sent (StatusId = 2 - Sent)
                        clsEmail.UpdateQueueStatus(email.Id, 2, true);
                        _logger.LogInformation("Email sent successfully to {email}", email.ToEmail);
                    }
                    else
                    {
                        // Mark as failed (StatusId = 3 - Failed)
                        clsEmail.UpdateQueueStatus(email.Id, 3);
                        _logger.LogWarning("Failed to send email to {email}", email.ToEmail);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing email queue item {id}", email.Id);
                    // Mark as failed
                    clsEmail.UpdateQueueStatus(email.Id, 3);
                }

                // Small delay between emails to avoid overwhelming the SMTP server
                await Task.Delay(1000);
            }
        }
    }
}
