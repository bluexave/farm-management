using Farm.Business.Auth;
using Farm.Business.Employee;
using Farm.Business.Enrollment;
using Farm.Business.Sessions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Farm.Business;

public static class BusinessServiceCollectionExtensions
{
    public static IServiceCollection AddFarmBusiness(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<BrokerSettings>().Bind(configuration.GetSection("Broker"));
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<EnrollmentCodeHasher>();
        services.AddScoped<SessionService>();
        services.AddScoped<AdminLoginService>();
        services.AddScoped<LaborLoginService>();
        services.AddScoped<EnrollmentService>();
        services.AddScoped<WorkerEnrollmentService>();
        services.AddScoped<IEnrollmentEmailSender, SmtpEnrollmentEmailSender>();
        services.AddScoped<EmployeeManagementService>();
        return services;
    }
}
