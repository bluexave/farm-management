using Sylva.Data.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace Sylva.Data.InMemory;

public static class InMemorySylvaDataServiceCollectionExtensions
{
    public static IServiceCollection AddInMemorySylvaData(this IServiceCollection services)
    {
        services.AddSingleton(MockSylvaData.Create());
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
