using System.Net;
using System.Net.Mail;

namespace SmartSociety.Services
{
    public class EmailSettings
    {
        public string Host { get; set; } = "";
        public int Port { get; set; } = 587;
        public string UserName { get; set; } = "";
        public string Password { get; set; } = "";
        public string FromAddress { get; set; } = "";
        public string FromName { get; set; } = "SmartSociety";
        public bool EnableSsl { get; set; } = true;
    }

    public class EmailService
    {
        private readonly EmailSettings _settings;
        private readonly ILogger<EmailService> _logger;

        public EmailService(EmailSettings settings, ILogger<EmailService> logger)
        {
            _settings = settings;
            _logger = logger;
        }

        // False while appsettings still has the placeholder values -> emails are skipped quietly
        public bool IsConfigured =>
            !string.IsNullOrWhiteSpace(_settings.Host) &&
            !string.IsNullOrWhiteSpace(_settings.UserName) &&
            !string.IsNullOrWhiteSpace(_settings.Password) &&
            !_settings.UserName.StartsWith("YOUR_", StringComparison.OrdinalIgnoreCase) &&
            !_settings.Password.StartsWith("YOUR_", StringComparison.OrdinalIgnoreCase);

        // Runs the email in the background so the web page never waits for SMTP.
        // Only pass plain values (strings/numbers) into the lambda, never DbContext objects.
        public void Enqueue(Func<Task> work)
        {
            if (!IsConfigured) return;
            _ = Task.Run(async () =>
            {
                try { await work(); }
                catch (Exception ex) { _logger.LogError(ex, "Background email failed"); }
            });
        }

        public async Task SendAsync(string toEmail, string toName, string subject, string htmlBody)
        {
            if (!IsConfigured)
            {
                _logger.LogInformation("Email skipped (EmailSettings not configured): {Subject}", subject);
                return;
            }

            try
            {
                using var smtp = new SmtpClient(_settings.Host, _settings.Port);
                smtp.Credentials = new NetworkCredential(_settings.UserName, _settings.Password);
                smtp.EnableSsl = _settings.EnableSsl;
                smtp.DeliveryMethod = SmtpDeliveryMethod.Network;
                smtp.Timeout = 15000;

                using var message = new MailMessage();
                message.From = new MailAddress(_settings.FromAddress, _settings.FromName);
                message.To.Add(new MailAddress(toEmail, toName));
                message.Subject = subject;
                message.Body = htmlBody;
                message.IsBodyHtml = true;

                await smtp.SendMailAsync(message);
                _logger.LogInformation("Email sent to {Email}: {Subject}", toEmail, subject);
            }
            catch (Exception ex)
            {
                // Log but never crash the app over a failed email
                _logger.LogError(ex, "Failed to send email to {Email}: {Subject}", toEmail, subject);
            }
        }

        // ── Templated email builders ─────────────────────────────────

        public Task SendComplaintAssignedAsync(string toEmail, string residentName,
            string category, string description, string status)
        {
            var subject = $"Your complaint has been assigned — {category}";
            var body = BuildTemplate(
                title: "Complaint Update",
                subtitle: $"Your {category} complaint has been assigned to our maintenance staff.",
                accentColor: "#f59e0b",
                iconEmoji: "🔧",
                rows: new[]
                {
                    ("Category",    category),
                    ("Description", description.Length > 120 ? description[..120] + "…" : description),
                    ("Status",      status)
                },
                footerNote: "Our team will resolve your complaint as soon as possible.",
                residentName: residentName
            );
            return SendAsync(toEmail, residentName, subject, body);
        }

        public Task SendBillCreatedAsync(string toEmail, string residentName,
            string flatInfo, decimal amount, string dueDate)
        {
            var subject = $"New maintenance bill — Rs. {amount:N0} due {dueDate}";
            var body = BuildTemplate(
                title: "New Maintenance Bill",
                subtitle: $"A maintenance bill has been generated for your flat.",
                accentColor: "#2563eb",
                iconEmoji: "💰",
                rows: new[]
                {
                    ("Flat",       flatInfo),
                    ("Amount Due", $"Rs. {amount:N2}"),
                    ("Due Date",   dueDate),
                    ("Status",     "Pending")
                },
                footerNote: "Please log in to the SmartSociety portal to view and pay your bill.",
                residentName: residentName
            );
            return SendAsync(toEmail, residentName, subject, body);
        }

        public Task SendEmergencyAlertAsync(string toEmail, string residentName,
            string title, string message)
        {
            var subject = $"🚨 EMERGENCY ALERT: {title}";
            var body = BuildTemplate(
                title: "Emergency Alert",
                subtitle: title,
                accentColor: "#dc2626",
                iconEmoji: "🚨",
                rows: new[]
                {
                    ("Message", message),
                    ("Time",    DateTime.Now.ToString("dd MMM yyyy · hh:mm tt"))
                },
                footerNote: "Please follow all safety instructions. Contact society security if needed.",
                residentName: residentName,
                isUrgent: true
            );
            return SendAsync(toEmail, residentName, subject, body);
        }

        public Task SendVisitorPassAsync(string toEmail, string residentName,
            string visitorName, string passCode, string validFrom, string validUntil)
        {
            var subject = $"Visitor gate pass created — {visitorName}";
            var body = BuildTemplate(
                title: "Visitor Gate Pass Created",
                subtitle: $"A gate pass has been issued for your visitor.",
                accentColor: "#7c3aed",
                iconEmoji: "🔑",
                rows: new[]
                {
                    ("Visitor",     visitorName),
                    ("Pass Code",   passCode),
                    ("Valid From",  validFrom),
                    ("Valid Until", validUntil)
                },
                footerNote: "Share the pass code with your visitor. The guard will verify it at the gate.",
                residentName: residentName
            );
            return SendAsync(toEmail, residentName, subject, body);
        }

        public Task SendComplaintResolvedAsync(string toEmail, string residentName,
            string category, string description)
        {
            var subject = $"Your complaint has been resolved — {category}";
            var body = BuildTemplate(
                title: "Complaint Resolved",
                subtitle: $"Your {category} complaint has been resolved.",
                accentColor: "#059669",
                iconEmoji: "✅",
                rows: new[]
                {
                    ("Category",    category),
                    ("Description", description.Length > 120 ? description[..120] + "…" : description),
                    ("Status",      "Resolved")
                },
                footerNote: "Thank you for your patience. Please contact us if the issue persists.",
                residentName: residentName
            );
            return SendAsync(toEmail, residentName, subject, body);
        }

        // ── HTML template ─────────────────────────────────────────────
        private static string BuildTemplate(
            string title, string subtitle, string accentColor, string iconEmoji,
            (string label, string value)[] rows, string footerNote,
            string residentName, bool isUrgent = false)
        {
            static string E(string? s) => System.Net.WebUtility.HtmlEncode(s ?? "");
            subtitle = E(subtitle);
            residentName = E(residentName);

            var rowsHtml = string.Join("", rows.Select(r => $"""
                <tr>
                    <td style="padding:8px 16px;font-size:13px;color:#64748b;
                               white-space:nowrap;vertical-align:top;">{E(r.label)}</td>
                    <td style="padding:8px 16px;font-size:13px;color:#0f172a;
                               font-weight:600;">{E(r.value)}</td>
                </tr>
                """));

            var urgentBanner = isUrgent ? $"""
                <div style="background:#dc2626;color:white;text-align:center;
                            padding:10px;font-size:13px;font-weight:700;
                            letter-spacing:0.05em;">
                    ⚠ URGENT — ACTION MAY BE REQUIRED
                </div>
                """ : "";

            return $"""
                <!DOCTYPE html>
                <html>
                <head><meta charset="utf-8" /></head>
                <body style="margin:0;padding:0;background:#f1f5f9;
                             font-family:-apple-system,BlinkMacSystemFont,'Segoe UI',sans-serif;">

                  <table width="100%" cellpadding="0" cellspacing="0">
                    <tr><td align="center" style="padding:32px 16px;">

                      <table width="560" cellpadding="0" cellspacing="0"
                             style="background:white;border-radius:16px;
                                    overflow:hidden;box-shadow:0 4px 24px rgba(0,0,0,0.08);">

                        <!-- Header -->
                        <tr>
                          <td style="background:{accentColor};padding:28px 32px;">
                            <div style="font-size:32px;margin-bottom:8px;">{iconEmoji}</div>
                            <div style="color:white;font-size:22px;font-weight:700;">
                              {title}
                            </div>
                            <div style="color:rgba(255,255,255,0.85);font-size:14px;margin-top:4px;">
                              {subtitle}
                            </div>
                          </td>
                        </tr>

                        {urgentBanner}

                        <!-- Greeting -->
                        <tr>
                          <td style="padding:24px 32px 8px;">
                            <p style="margin:0;font-size:15px;color:#0f172a;">
                              Dear <strong>{residentName}</strong>,
                            </p>
                          </td>
                        </tr>

                        <!-- Details table -->
                        <tr>
                          <td style="padding:8px 16px 8px;">
                            <table width="100%" cellpadding="0" cellspacing="0"
                                   style="background:#f8fafc;border-radius:12px;
                                          border:1px solid #e2e8f0;overflow:hidden;">
                              {rowsHtml}
                            </table>
                          </td>
                        </tr>

                        <!-- Footer note -->
                        <tr>
                          <td style="padding:16px 32px 8px;">
                            <p style="margin:0;font-size:13px;color:#64748b;
                                      line-height:1.6;">
                              {footerNote}
                            </p>
                          </td>
                        </tr>

                        <!-- Divider -->
                        <tr>
                          <td style="padding:16px 32px;">
                            <hr style="border:none;border-top:1px solid #e2e8f0;" />
                          </td>
                        </tr>

                        <!-- Brand footer -->
                        <tr>
                          <td style="padding:0 32px 28px;text-align:center;">
                            <div style="font-size:16px;font-weight:700;color:{accentColor};">
                              Smart<span style="color:#0f172a;">Society</span>
                            </div>
                            <div style="font-size:11px;color:#94a3b8;margin-top:4px;">
                              Community Management Platform · {DateTime.Now:yyyy}
                            </div>
                          </td>
                        </tr>

                      </table>
                    </td></tr>
                  </table>

                </body>
                </html>
                """;
        }
    }
}
