namespace Farm.Api.Employee;

public sealed record EmployeeResponse(
    int Id,
    string Name,
    string? Email,
    string Role,
    bool IsActive,
    DateTimeOffset CreatedAt);
