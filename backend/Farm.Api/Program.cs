using Farm.Api.Auth;
using Farm.Api.Employee;
using Farm.Api.Email;
using Farm.Api.Hosting;
using Farm.Business;
using Farm.Business.Enrollment;
using Farm.Data.InMemory;
using Farm.Data.Models;
using Microsoft.AspNetCore.HttpOverrides;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHostingSettings(builder.Configuration);
builder.Services.AddFarmBusiness(builder.Configuration);
builder.Services.AddScoped<IEnrollmentEmailSender, SmtpEnrollmentEmailSender>();
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter<RoleType>());
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter<EmployeeStatus>());
});

var data = builder.Configuration.GetSection(DataSettings.SectionName).Get<DataSettings>() ?? new DataSettings();
if (string.IsNullOrWhiteSpace(data.Provider))
    throw new InvalidOperationException("Data:Provider is required.");
if (data.IsInMemory)
    builder.Services.AddInMemoryFarmData();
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

if (forwardedHeaders.Enabled)
    app.UseForwardedHeaders();
if (cors.Enabled)
    app.UseCors(HostingSettingsRegistration.CorsPolicyName);
if (spa.ServeStaticFiles)
    app.UseStaticFiles();

app.MapAdminLogin();
app.MapEmployeeEndpoints();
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
