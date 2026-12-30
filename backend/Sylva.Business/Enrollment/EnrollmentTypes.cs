namespace Sylva.Business.Enrollment;

public sealed record IssuedEnrollmentCode(string Code, DateTimeOffset ExpiresAt);

public sealed record EnrollmentResult(int EmployeeId, string BrokerUri, string QueueName);
