using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Sylva.Api.Hosting;

public sealed class DataSettings
{
    public const string SectionName = "Data";

    public string Provider { get; set; } = "";

    public string? ConnectionString { get; set; }

    public bool IsInMemory => Provider.Equals("InMemory", StringComparison.OrdinalIgnoreCase);
}

public sealed class CorsSettings
{
    public const string SectionName = "Cors";

    public bool Enabled { get; set; }

    public string[] AllowedOrigins { get; set; } = [];
}

public sealed class SpaSettings
{
    public const string SectionName = "Spa";

    public bool ServeStaticFiles { get; set; }
}

public sealed class ForwardedHeadersSettings
{
    public const string SectionName = "ForwardedHeaders";

    public bool Enabled { get; set; }
}

public static class HostingSettingsRegistration
{
    public const string CorsPolicyName = "ConfiguredOrigins";

    public static IServiceCollection AddHostingSettings(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<DataSettings>()
            .Bind(configuration.GetSection(DataSettings.SectionName))
            .Validate(static settings => !string.IsNullOrWhiteSpace(settings.Provider), "Data:Provider is required.")
            .Validate(
                static settings => settings.IsInMemory || !string.IsNullOrWhiteSpace(settings.ConnectionString),
                "Data:ConnectionString is required when Data:Provider is not InMemory.")
            .ValidateOnStart();

        services.AddOptions<CorsSettings>()
            .Bind(configuration.GetSection(CorsSettings.SectionName))
            .Validate(CorsOriginsAreValid, "Cors:AllowedOrigins must be absolute http or https origins when CORS is enabled.")
            .ValidateOnStart();

        services.AddOptions<SpaSettings>()
            .Bind(configuration.GetSection(SpaSettings.SectionName))
            .ValidateOnStart();

        services.AddOptions<ForwardedHeadersSettings>()
            .Bind(configuration.GetSection(ForwardedHeadersSettings.SectionName))
            .ValidateOnStart();

        return services;
    }

    public static bool CorsOriginsAreValid(CorsSettings settings)
    {
        if (settings.AllowedOrigins.Any(static origin => !IsAbsoluteHttpOrigin(origin)))
            return false;

        return !settings.Enabled || settings.AllowedOrigins.Length > 0;
    }

    public static bool IsAbsoluteHttpOrigin(string origin)
    {
        if (string.IsNullOrWhiteSpace(origin) || origin == "*")
            return false;

        if (!Uri.TryCreate(origin, UriKind.Absolute, out var uri))
            return false;

        return uri.Scheme is "http" or "https"
            && uri.AbsolutePath is "" or "/"
            && string.IsNullOrEmpty(uri.Query)
            && string.IsNullOrEmpty(uri.Fragment);
    }
}
