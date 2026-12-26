using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Configuration;

namespace Sylva.Business.Enrollment;

public sealed class SmtpEnrollmentEmailSender(IConfiguration configuration) : IEnrollmentEmailSender
{
    public async Task SendAsync(string sender, string recipient, string code, DateTimeOffset expiresAt, CancellationToken ct)
    {
        var host = configuration["Smtp:Host"];
        if (string.IsNullOrWhiteSpace(host))
            throw new EnrollmentEmailException("The mail server is not configured.");
        if (!MailAddress.TryCreate(sender, out var from) || !string.Equals(from.Address, sender, StringComparison.OrdinalIgnoreCase))
            throw new EnrollmentEmailException("The administrator's sender email is invalid.");

        var portText = configuration["Smtp:Port"];
        var port = 587;
        if (portText is not null && (!int.TryParse(portText, out port) || port is < 1 or > 65535))
            throw new EnrollmentEmailException("The mail server port is invalid.");
        using var client = new SmtpClient(host, port) { EnableSsl = true, UseDefaultCredentials = false };
        var username = configuration["Smtp:Username"];
        if (string.IsNullOrWhiteSpace(username))
            throw new EnrollmentEmailException("The mail server username is not configured.");
        var password = configuration["Smtp:Password"];
        if (string.IsNullOrWhiteSpace(password))
            throw new EnrollmentEmailException("The mail server password is not configured.");
        client.Credentials = new NetworkCredential(username, password);
        using var message = new MailMessage
        {
            From = from,
            Subject = "Farm employee enrollment",
            Body = $"Your enrollment code is {code}. It expires at {expiresAt:u}. Only the most recently issued code can be used."
        };
        message.To.Add(recipient);
        try
        {
            await client.SendMailAsync(message, ct);
        }
        catch (SmtpException)
        {
            throw new EnrollmentEmailException("The mail server could not accept the enrollment email.");
        }
    }
}
