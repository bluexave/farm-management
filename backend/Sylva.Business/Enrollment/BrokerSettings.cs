namespace Sylva.Business.Enrollment;

public sealed class BrokerSettings
{
    public string Uri { get; set; } = string.Empty;
    public string QueueName { get; set; } = "farm-submissions";
}
