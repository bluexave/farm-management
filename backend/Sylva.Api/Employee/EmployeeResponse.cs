using System.Text.Json.Serialization;

namespace Sylva.Api.Employee;

/// <summary>Employee details and the outcome of an enrollment email attempt, when applicable.</summary>
public sealed record EmployeeResponse(
    int Id,
    string Name,
    string? Email,
    string Role,
    string Status,
    DateTimeOffset CreatedAt,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? EnrollmentEmailStatus = null);
