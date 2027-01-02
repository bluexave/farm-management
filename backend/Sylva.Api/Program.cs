using Sylva.Api.Auth;
using Sylva.Api.Employee;
using Sylva.Api.Hosting;
using Sylva.Business;
using Sylva.Business.Enrollment;
using Sylva.Data.InMemory;
using Sylva.Data.Models;
using Microsoft.AspNetCore.HttpOverrides;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddWindowsService();
builder.Services.AddHostingSettings(builder.Configuration);
builder.Services.AddSylvaBusiness(builder.Configuration);
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter<RoleType>());
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter<EmployeeStatus>());
});
builder.Services
    .AddAuthentication(SessionAuthenticationHandler.SchemeName)
    .AddScheme<AuthenticationSchemeOptions, SessionAuthenticationHandler>(
        SessionAuthenticationHandler.SchemeName,
        _ => { });
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("Admin", policy =>
    {
        policy.AddAuthenticationSchemes(SessionAuthenticationHandler.SchemeName);
        policy.RequireAuthenticatedUser();
        policy.RequireRole(RoleType.Admin.ToString());
    });
});

var data = builder.Configuration.GetSection(DataSettings.SectionName).Get<DataSettings>() ?? new DataSettings();
if (string.IsNullOrWhiteSpace(data.Provider))
    throw new InvalidOperationException("Data:Provider is required.");
if (data.IsInMemory)
    builder.Services.AddInMemorySylvaData();
else
    throw new InvalidOperationException($"Data provider '{data.Provider}' is not implemented.");

var cors = builder.Configuration.GetSection(CorsSettings.SectionName).Get<CorsSettings>() ?? new CorsSettings();
if (cors.Enabled)
{
    builder.Services.AddCors(options =>
    {
        options.AddPolicy(HostingSettingsRegistration.CorsPolicyName, policy =>
        {
            policy.WithOrigins(cors.AllowedOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod();
        });
    });
}

var forwardedHeaders = builder.Configuration.GetSection(ForwardedHeadersSettings.SectionName).Get<ForwardedHeadersSettings>() ?? new ForwardedHeadersSettings();
if (forwardedHeaders.Enabled)
{
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;
    });
}

var spa = builder.Configuration.GetSection(SpaSettings.SectionName).Get<SpaSettings>() ?? new SpaSettings();
var app = builder.Build();

try
{
    app.Services.GetRequiredService<ISmtpSecretsHandler>().Load();
}
catch (InvalidOperationException ex)
{
    app.Logger.LogCritical("SMTP startup validation failed: {Reason}", ex.Message);
    throw;
}

if (forwardedHeaders.Enabled)
    app.UseForwardedHeaders();
if (cors.Enabled)
    app.UseCors(HostingSettingsRegistration.CorsPolicyName);
if (spa.ServeStaticFiles)
    app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.MapAdminLogin();
app.MapEmployeeEndpoints();
app.MapWorkerEnrollment();
if (spa.ServeStaticFiles)
{
    app.MapFallback(async (HttpContext context, IWebHostEnvironment environment) =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        var indexFile = environment.WebRootFileProvider.GetFileInfo("index.html");
        if (!indexFile.Exists)
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        context.Response.ContentType = "text/html";
        await using var stream = indexFile.CreateReadStream();
        await stream.CopyToAsync(context.Response.Body);
    });
}
else
{
    app.MapGet("/", () => "Hello World!");
}

app.Run();

public partial class Program;
