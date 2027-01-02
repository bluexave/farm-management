using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using MimeKit;

namespace Sylva.Business.Enrollment;

public sealed class SmtpEnrollmentEmailSender(
    IConfiguration configuration, ISmtpSecretsHandler secretsHandler) : IEnrollmentEmailSender
{
    public async Task SendAsync(string sender, string recipient, string code, DateTimeOffset expiresAt, CancellationToken ct)
    {
        var host = configuration["Smtp:Host"];
        if (string.IsNullOrWhiteSpace(host))
            throw new EnrollmentEmailException("The mail server is not configured.");
        if (!System.Net.Mail.MailAddress.TryCreate(sender, out var from) ||
            !string.Equals(from.Address, sender, StringComparison.OrdinalIgnoreCase))
            throw new EnrollmentEmailException("The administrator's sender email is invalid.");

        var portText = configuration["Smtp:Port"];
        var port = 587;
        if (portText is not null && (!int.TryParse(portText, out port) || port is < 1 or > 65535))
            throw new EnrollmentEmailException("The mail server port is invalid.");

        SmtpCredentials credentials;
        try
        {
            credentials = secretsHandler.Load();
        }
        catch (InvalidOperationException ex)
        {
            throw new EnrollmentEmailException(ex.Message);
        }

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(from.DisplayName, from.Address));
        message.To.Add(MailboxAddress.Parse(recipient));
        message.Subject = "SylvaLens Enrollment";
        message.Body = new TextPart("plain")
        {
            Text = $"Your enrollment code is {code}. It expires at {expiresAt:u}. Only the most recently issued code can be used."
        };

        try
        {
            using var client = new SmtpClient();
            await client.ConnectAsync(host, port, SecureSocketOptions.StartTls, ct);
            await client.AuthenticateAsync(credentials.Username, credentials.Password, ct);
            await client.SendAsync(new SmtpSendRequest(message), ct);
        }
        catch (Exception ex) when (ex is MailKit.ServiceNotConnectedException or
            MailKit.ServiceNotAuthenticatedException or SmtpCommandException or SmtpProtocolException or
            AuthenticationException or SslHandshakeException or
            System.Security.Authentication.AuthenticationException or NotSupportedException or IOException or
            System.Net.Sockets.SocketException)
        {
            throw new EnrollmentEmailException("The mail server could not accept the enrollment email.");
        }
    }
}
