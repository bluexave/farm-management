namespace Sylva.Data.Repositories;

public interface IWorkerEnrollmentRepository
{
    WorkerEnrollmentResult TryEnroll(string codeHash, string publicKey, string fingerprint, DateTimeOffset now);
    IReadOnlyList<string> ListBlocked();
    bool Unblock(string fingerprint);
}

public enum WorkerEnrollmentStatus { Enrolled, InvalidCode, Blocked }

public sealed record WorkerEnrollmentResult(WorkerEnrollmentStatus Status, int? DeviceKeyId = null);
