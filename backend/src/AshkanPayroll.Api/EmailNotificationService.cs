using System.Net;
using System.Net.Mail;

namespace AshkanPayroll.Api;

public sealed class EmailNotificationService(IConfiguration configuration, ILogger<EmailNotificationService> logger)
{
    public async Task<bool> SendPayslipNoticeAsync(string recipient, string employeeName, string documentNumber, CancellationToken ct)
    {
        var section = configuration.GetSection("Email");
        var host = section["Host"]; var from = section["From"];
        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(from)) return false;
        var port = int.TryParse(section["Port"], out var parsedPort) ? parsedPort : 587;
        using var message = new MailMessage(from, recipient)
        {
            Subject = "Your Ashkan Payroll payslip is available",
            Body = $"Hello {WebUtility.HtmlEncode(employeeName)},\r\n\r\nYour payslip document {WebUtility.HtmlEncode(documentNumber)} is ready. Sign in to Ashkan Payroll to view it securely.\r\n\r\nThis email does not contain salary details or an attachment.",
            IsBodyHtml = false
        };
        using var client = new SmtpClient(host, port) { EnableSsl = section.GetValue("EnableSsl", true), DeliveryMethod = SmtpDeliveryMethod.Network };
        var username = section["Username"]; var password = section["Password"];
        if (!string.IsNullOrWhiteSpace(username)) client.Credentials = new NetworkCredential(username, password);
        try { await client.SendMailAsync(message, ct); return true; }
        catch (Exception ex) when (ex is SmtpException or InvalidOperationException) { logger.LogError(ex, "Payslip notification email could not be sent to {Recipient}.", recipient); throw; }
    }
}
