using Sylva.Business.Employee;
using System.Security.Claims;

namespace Sylva.Api.Employee;

public static class EmployeeEndpoints
{
    public static IEndpointRouteBuilder MapEmployeeEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/employees", CreateAsync)
            .WithName("CreateEmployee")
            .RequireAuthorization("Admin");

        app.MapGet("/api/employees", ListAsync)
            .WithName("ListEmployees")
            .RequireAuthorization("Admin");

        app.MapGet("/api/employees/{id}", GetAsync)
            .WithName("GetEmployee")
            .RequireAuthorization("Admin");

        app.MapPut("/api/employees/{id}", UpdateAsync)
            .WithName("UpdateEmployee")
            .RequireAuthorization("Admin");

        return app;
    }

    private static async Task<IResult> CreateAsync(
        CreateEmployeeRequest request,
        HttpRequest httpRequest,
        EmployeeManagementService service,
        CancellationToken ct)
    {
        var adminEmployeeId = GetAdminEmployeeId(httpRequest.HttpContext.User);

        try
        {
            var result = await service.CreateAsync(request, adminEmployeeId, ct);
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
            return TypedResults.Forbid();
        }
    }

    private static async Task<IResult> ListAsync(
        HttpRequest httpRequest,
        EmployeeManagementService service,
        CancellationToken ct)
    {
        var adminEmployeeId = GetAdminEmployeeId(httpRequest.HttpContext.User);

        try
        {
            var employeesList = await service.ListAsync(adminEmployeeId, ct);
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
            return TypedResults.Forbid();
        }
    }

    private static async Task<IResult> GetAsync(
        int id,
        HttpRequest httpRequest,
        EmployeeManagementService service,
        CancellationToken ct)
    {
        var adminEmployeeId = GetAdminEmployeeId(httpRequest.HttpContext.User);

        try
        {
            var employee = await service.GetAsync(id, adminEmployeeId, ct);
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
            return TypedResults.Forbid();
        }
    }

    private static async Task<IResult> UpdateAsync(
        int id,
        UpdateEmployeeRequest request,
        HttpRequest httpRequest,
        EmployeeManagementService service,
        CancellationToken ct)
    {
        var adminEmployeeId = GetAdminEmployeeId(httpRequest.HttpContext.User);

        try
        {
            var result = await service.UpdateAsync(id, request, adminEmployeeId, ct);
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
            return TypedResults.Forbid();
        }
    }

    private static int GetAdminEmployeeId(ClaimsPrincipal user)
    {
        var value = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(value, out var employeeId) ? employeeId : throw new UnauthorizedAccessException();
    }
}
