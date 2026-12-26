using Sylva.Business.Enrollment;
using Sylva.Business.Security;
using Sylva.Data.Models;
using Sylva.Data.Repositories;
using Microsoft.Extensions.Logging;
using System.Net.Mail;

namespace Sylva.Business.Employee;

public sealed class EmployeeManagementService(
    IEmployeeRepository employees,
    IUnitOfWork unitOfWork,
    EnrollmentService enrollmentService,
    IEnrollmentEmailSender emailSender,
    ILogger<EmployeeManagementService> logger,
    TimeProvider time)
{
    public async Task<EmployeeManagementResult> CreateAsync(
        CreateEmployeeRequest request, int adminEmployeeId, CancellationToken ct)
    {
        var admin = await RequireAdminAsync(adminEmployeeId, ct);
        if (string.IsNullOrWhiteSpace(request.Name))
            throw new ArgumentException("Employee name is required.", nameof(request.Name));
        var email = ValidateEmail(request.Email);

        var role = request.Role ?? RoleType.Labor;
        if (role != RoleType.Admin && role != RoleType.Labor)
            throw new ArgumentException("Invalid employee role.", nameof(request.Role));
        if (role == RoleType.Admin && string.IsNullOrWhiteSpace(request.Username))
            throw new ArgumentException("Username is required for an admin.", nameof(request.Username));
        if (role == RoleType.Admin && string.IsNullOrEmpty(request.Password))
            throw new ArgumentException("Password is required for an admin.", nameof(request.Password));

        var now = time.GetUtcNow();
        var employee = new Sylva.Data.Models.Employee
        {
            Name = request.Name.Trim(),
            Email = email,
            Role = role,
            Status = role == RoleType.Admin ? EmployeeStatus.Ready : EmployeeStatus.Initialized,
            CreatedAt = now
        };
        var account = new UserAccount
        {
            Username = role == RoleType.Admin ? request.Username!.Trim() : null,
            PasswordHash = role == RoleType.Admin ? PasswordHashing.Hash(request.Password!) : null
        };

        for (var attempt = 0; attempt < 100; attempt++)
        {
            var prepared = role == RoleType.Labor ? enrollmentService.PrepareInitialCode(0) : default;
            var result = employees.TryRegister(employee, account, prepared.Stored, now);
            if (result == EmployeeRegistrationResult.UsernameTaken)
                throw new ArgumentException("Username is already in use.", nameof(request.Username));
            if (result == EmployeeRegistrationResult.Created)
            {
                await unitOfWork.SaveChangesAsync(ct);
                var delivery = prepared.Issued is null ? null : await SendCodeAsync(admin, employee, prepared.Issued, ct);
                return new EmployeeManagementResult(employee, delivery);
            }
        }

        throw new InvalidOperationException("Unable to issue an enrollment code. Please try again.");
    }

    public async Task<EmployeeManagementResult?> UpdateAsync(
        int id, UpdateEmployeeRequest request, int adminEmployeeId, CancellationToken ct)
    {
        var admin = await RequireAdminAsync(adminEmployeeId, ct);
        var employee = await employees.FindWithAccountAsync(id, ct);
        if (employee is null)
            return null;
        var email = request.Email is null ? null : ValidateEmail(request.Email);
        if (request.ResetEnrollment && request.Status is not (null or EmployeeStatus.Initialized))
            throw new ArgumentException("Enrollment restart cannot be combined with another status change.", nameof(request.Status));

        IssuedEnrollmentCode? issued = null;
        if (request.ResetEnrollment)
        {
            if (employee.Role != RoleType.Labor)
                throw new ArgumentException("Only labor employees can restart enrollment.", nameof(request.Status));
            if (email is null)
                ValidateEmail(employee.Email);

            var now = time.GetUtcNow();
            for (var attempt = 0; attempt < 100; attempt++)
            {
                var prepared = enrollmentService.PrepareInitialCode(employee.Id);
                var result = employees.TryReinitialize(employee.Id, prepared.Stored, now);
                if (result == EmployeeReinitializationResult.EnrollmentCodeTaken)
                    continue;
                if (result == EmployeeReinitializationResult.InvalidStatus)
                    throw new ArgumentException("Only labor employees can restart enrollment.", nameof(request.Status));
                issued = prepared.Issued;
                break;
            }
            if (issued is null)
                throw new InvalidOperationException("Unable to issue an enrollment code. Please try again.");
        }
        else if (request.Status is not null && request.Status != employee.Status)
        {
            if (!employees.TryChangeStatus(employee.Id, request.Status.Value, time.GetUtcNow()))
                throw new ArgumentException("Invalid employee status transition.", nameof(request.Status));
        }

        if (!string.IsNullOrWhiteSpace(request.Name))
            employee.Name = request.Name.Trim();
        if (email is not null)
            employee.Email = email;

        await unitOfWork.SaveChangesAsync(ct);
        var delivery = issued is null ? null : await SendCodeAsync(admin, employee, issued, ct);
        return new EmployeeManagementResult(employee, delivery);
    }

    public async Task<Sylva.Data.Models.Employee?> GetAsync(int id, int adminEmployeeId, CancellationToken ct)
    {
        await RequireAdminAsync(adminEmployeeId, ct);
        return await employees.FindWithAccountAsync(id, ct);
    }

    public async Task<List<Sylva.Data.Models.Employee>> ListAsync(int adminEmployeeId, CancellationToken ct)
    {
        await RequireAdminAsync(adminEmployeeId, ct);
        return await employees.ListAsync(ct);
    }

    private async Task<Sylva.Data.Models.Employee> RequireAdminAsync(int adminEmployeeId, CancellationToken ct)
    {
        var admin = await employees.FindWithAccountAsync(adminEmployeeId, ct);
        if (admin?.Status != EmployeeStatus.Ready || admin.Role != RoleType.Admin)
            throw new UnauthorizedAccessException("Only ready admin employees can manage employees.");
        return admin;
    }

    private static string ValidateEmail(string? email)
    {
        var trimmed = email?.Trim();
        if (string.IsNullOrEmpty(trimmed) || !MailAddress.TryCreate(trimmed, out var address)
            || !string.Equals(address.Address, trimmed, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("A valid employee email is required.", nameof(CreateEmployeeRequest.Email));
        return trimmed;
    }

    private async Task<string> SendCodeAsync(
        Sylva.Data.Models.Employee admin, Sylva.Data.Models.Employee employee, IssuedEnrollmentCode code, CancellationToken ct)
    {
        try
        {
            await emailSender.SendAsync(admin.Email ?? string.Empty, employee.Email!, code.Code, code.ExpiresAt, ct);
            return "Sent";
        }
        catch (EnrollmentEmailException ex)
        {
            logger.LogWarning("Enrollment email for employee {EmployeeId} failed: {Reason}", employee.Id, ex.Message);
            return "Failed";
        }
    }
}

public sealed record EmployeeManagementResult(Sylva.Data.Models.Employee Employee, string? EnrollmentEmailStatus);

public sealed class CreateEmployeeRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Email { get; set; }
    public RoleType? Role { get; set; }
    public string? Username { get; set; }
    public string? Password { get; set; }
}

public sealed class UpdateEmployeeRequest
{
    public string? Name { get; set; }
    public string? Email { get; set; }
    public EmployeeStatus? Status { get; set; }
    public bool ResetEnrollment { get; set; }
}
