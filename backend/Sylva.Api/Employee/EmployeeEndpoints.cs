using Sylva.Business.Employee;
using Sylva.Data.Repositories;
using Sylva.Api.Auth;
using Sylva.Business.Sessions;

namespace Sylva.Api.Employee;

public static class EmployeeEndpoints
{
    public static IEndpointRouteBuilder MapEmployeeEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/employees", CreateAsync)
            .WithName("CreateEmployee");

        app.MapGet("/api/employees", ListAsync)
            .WithName("ListEmployees");

        app.MapGet("/api/employees/{id}", GetAsync)
            .WithName("GetEmployee");

        app.MapPut("/api/employees/{id}", UpdateAsync)
            .WithName("UpdateEmployee");

        return app;
    }

    private static async Task<IResult> CreateAsync(
        CreateEmployeeRequest request,
        HttpRequest httpRequest,
        ISessionRepository sessions,
        IEmployeeRepository employees,
        SessionService sessionService,
        EmployeeManagementService service,
        CancellationToken ct)
    {
        // Validate admin session
        var (isValid, adminEmployeeId, errorResult) = 
            await httpRequest.ValidateAdminSessionAsync(sessions, employees, sessionService, ct);
        
        if (!isValid)
            return errorResult!;

        try
        {
            var result = await service.CreateAsync(request, adminEmployeeId!.Value, ct);
            var employee = result.Employee;
            var response = new EmployeeResponse(
                employee.Id,
                employee.Name,
                employee.Email,
                employee.Role.ToString(),
                employee.Status.ToString(),
                employee.CreatedAt,
                result.EnrollmentEmailStatus);
            
            httpRequest.HttpContext.Response.Headers.CacheControl = "no-store";
            return TypedResults.Created($"/api/employees/{employee.Id}", response);
        }
        catch (ArgumentException ex)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                [ex.ParamName ?? "request"] = [ex.Message]
            });
        }
        catch (UnauthorizedAccessException)
        {
            return TypedResults.Unauthorized();
        }
    }

    private static async Task<IResult> ListAsync(
        HttpRequest httpRequest,
        ISessionRepository sessions,
        IEmployeeRepository employees,
        SessionService sessionService,
        EmployeeManagementService service,
        CancellationToken ct)
    {
        // Validate admin session
        var (isValid, adminEmployeeId, errorResult) = 
            await httpRequest.ValidateAdminSessionAsync(sessions, employees, sessionService, ct);
        
        if (!isValid)
            return errorResult!;

        try
        {
            var employeesList = await service.ListAsync(adminEmployeeId!.Value, ct);
            var responses = employeesList.Select(e => new EmployeeResponse(
                e.Id,
                e.Name,
                e.Email,
                e.Role.ToString(),
                e.Status.ToString(),
                e.CreatedAt)).ToList();
            
            return TypedResults.Ok(responses);
        }
        catch (UnauthorizedAccessException)
        {
            return TypedResults.Unauthorized();
        }
    }

    private static async Task<IResult> GetAsync(
        int id,
        HttpRequest httpRequest,
        ISessionRepository sessions,
        IEmployeeRepository employees,
        SessionService sessionService,
        EmployeeManagementService service,
        CancellationToken ct)
    {
        // Validate admin session
        var (isValid, adminEmployeeId, errorResult) = 
            await httpRequest.ValidateAdminSessionAsync(sessions, employees, sessionService, ct);
        
        if (!isValid)
            return errorResult!;

        try
        {
            var employee = await service.GetAsync(id, adminEmployeeId!.Value, ct);
            if (employee is null)
                return TypedResults.NotFound();

            var response = new EmployeeResponse(
                employee.Id,
                employee.Name,
                employee.Email,
                employee.Role.ToString(),
                employee.Status.ToString(),
                employee.CreatedAt);
            
            return TypedResults.Ok(response);
        }
        catch (UnauthorizedAccessException)
        {
            return TypedResults.Unauthorized();
        }
    }

    private static async Task<IResult> UpdateAsync(
        int id,
        UpdateEmployeeRequest request,
        HttpRequest httpRequest,
        ISessionRepository sessions,
        IEmployeeRepository employees,
        SessionService sessionService,
        EmployeeManagementService service,
        CancellationToken ct)
    {
        // Validate admin session
        var (isValid, adminEmployeeId, errorResult) = 
            await httpRequest.ValidateAdminSessionAsync(sessions, employees, sessionService, ct);
        
        if (!isValid)
            return errorResult!;

        try
        {
            var result = await service.UpdateAsync(id, request, adminEmployeeId!.Value, ct);
            if (result is null)
                return TypedResults.NotFound();

            var employee = result.Employee;
            var response = new EmployeeResponse(
                employee.Id,
                employee.Name,
                employee.Email,
                employee.Role.ToString(),
                employee.Status.ToString(),
                employee.CreatedAt,
                result.EnrollmentEmailStatus);
            
            httpRequest.HttpContext.Response.Headers.CacheControl = "no-store";
            return TypedResults.Ok(response);
        }
        catch (ArgumentException ex)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                [ex.ParamName ?? "request"] = [ex.Message]
            });
        }
        catch (UnauthorizedAccessException)
        {
            return TypedResults.Unauthorized();
        }
    }
}
