namespace Sylva.Business.Enrollment;

public interface IEnrollmentEmailSender
{
    Task SendAsync(string sender, string recipient, string code, DateTimeOffset expiresAt, CancellationToken ct);
}

public sealed class EnrollmentEmailException(string message) : Exception(message);
