using Farm.Data.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace Farm.Data.InMemory;

public static class InMemoryFarmDataServiceCollectionExtensions
{
    public static IServiceCollection AddInMemoryFarmData(this IServiceCollection services)
    {
        services.AddSingleton(MockFarmData.Create());
        services.AddScoped<IEmployeeRepository, InMemoryEmployeeRepository>();
        services.AddScoped<IUserAccountRepository, InMemoryUserAccountRepository>();
        services.AddScoped<ISessionRepository, InMemorySessionRepository>();
        services.AddScoped<IDeviceKeyRepository, InMemoryDeviceKeyRepository>();
        services.AddScoped<IAuthChallengeRepository, InMemoryAuthChallengeRepository>();
        services.AddScoped<IEnrollmentRepository, InMemoryEnrollmentRepository>();
        services.AddScoped<IWorkerEnrollmentRepository, InMemoryWorkerEnrollmentRepository>();
        services.AddScoped<IUnitOfWork, InMemoryUnitOfWork>();
        return services;
    }
}
