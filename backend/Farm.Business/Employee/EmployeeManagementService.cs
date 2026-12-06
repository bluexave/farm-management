using Farm.Data.Models;
using Farm.Data.Repositories;

namespace Farm.Business.Employee;

public sealed class EmployeeManagementService(
    IEmployeeRepository employees)
{
    public async Task<Farm.Data.Models.Employee> CreateAsync(
        CreateEmployeeRequest request,
        int adminEmployeeId,
        CancellationToken ct)
    {
        // Verify admin is authorized and active
        var admin = await employees.FindWithAccountAsync(adminEmployeeId, ct);
        if (admin?.IsActive != true || admin.Role != RoleType.Admin)
        {
            throw new UnauthorizedAccessException("Only active admin employees can create new employees.");
        }

        // Validate request
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            throw new ArgumentException("Employee name is required.", nameof(request.Name));
        }

        // Create new employee
        var employee = new Farm.Data.Models.Employee
        {
            Name = request.Name.Trim(),
            Email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim(),
            Role = request.Role ?? RoleType.Labor,
            IsActive = true,
            CreatedAt = DateTimeOffset.UtcNow
        };

        employees.Add(employee);
        return await Task.FromResult(employee);
    }

    public async Task<Farm.Data.Models.Employee?> UpdateAsync(
        int id,
        UpdateEmployeeRequest request,
        int adminEmployeeId,
        CancellationToken ct)
    {
        // Verify admin is authorized and active
        var admin = await employees.FindWithAccountAsync(adminEmployeeId, ct);
        if (admin?.IsActive != true || admin.Role != RoleType.Admin)
        {
            throw new UnauthorizedAccessException("Only active admin employees can update employees.");
        }

        // Find employee to update
        var employee = await employees.FindWithAccountAsync(id, ct);
        if (employee is null)
        {
            return null;
        }

        // Apply updates (partial update pattern)
        if (!string.IsNullOrWhiteSpace(request.Name))
        {
            employee.Name = request.Name.Trim();
        }

        if (request.Email is not null)
        {
            employee.Email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim();
        }

        if (request.IsActive.HasValue)
        {
            employee.IsActive = request.IsActive.Value;
        }

        return await Task.FromResult(employee);
    }

    public async Task<Farm.Data.Models.Employee?> GetAsync(
        int id,
        int adminEmployeeId,
        CancellationToken ct)
    {
        // Verify admin is authorized and active
        var admin = await employees.FindWithAccountAsync(adminEmployeeId, ct);
        if (admin?.IsActive != true || admin.Role != RoleType.Admin)
        {
            throw new UnauthorizedAccessException("Only active admin employees can view employees.");
        }

        return await employees.FindWithAccountAsync(id, ct);
    }

    public async Task<List<Farm.Data.Models.Employee>> ListAsync(
        int adminEmployeeId,
        CancellationToken ct)
    {
        // Verify admin is authorized and active
        var admin = await employees.FindWithAccountAsync(adminEmployeeId, ct);
        if (admin?.IsActive != true || admin.Role != RoleType.Admin)
        {
            throw new UnauthorizedAccessException("Only active admin employees can list employees.");
        }

        return await employees.ListAsync(ct);
    }
}

public sealed class CreateEmployeeRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Email { get; set; }
    public RoleType? Role { get; set; }
}

public sealed class UpdateEmployeeRequest
{
    public string? Name { get; set; }
    public string? Email { get; set; }
    public bool? IsActive { get; set; }
}
