using Sylva.Business.Auth;
using Sylva.Business.Employee;
using Sylva.Business.Enrollment;
using Sylva.Business.Sessions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Sylva.Business;

public static class BusinessServiceCollectionExtensions
{
    public static IServiceCollection AddSylvaBusiness(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<BrokerSettings>().Bind(configuration.GetSection("Broker"));
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<EnrollmentCodeHasher>();
        services.AddScoped<EnrollmentCodeIssuer>();
        services.AddScoped<EnrollmentCodeRedemptionService>();
        services.AddScoped<DeviceKeyRevocationService>();
        services.AddScoped<SessionService>();
        services.AddScoped<AdminLoginService>();
        services.AddScoped<LaborLoginService>();
        services.AddScoped<EnrollmentService>();
        services.AddScoped<WorkerEnrollmentService>();
        services.AddSingleton<ISmtpSecretsHandler, SmtpSecretsHandler>();
        services.AddScoped<IEnrollmentEmailSender, SmtpEnrollmentEmailSender>();
        services.AddScoped<EmployeeManagementService>();
        return services;
    }
}
