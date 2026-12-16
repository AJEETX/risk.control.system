using Microsoft.Extensions.DependencyInjection.Extensions;
using risk.control.system.Helpers;
using risk.control.system.Services.Agent;
using risk.control.system.Services.Common;
using risk.control.system.Services.Fakes;
using risk.control.system.Services.Tool;

namespace risk.control.system.StartupExtensions;

/// <summary>
/// Swaps external cloud, location, verification, weather, and SMS services for local fakes in development.
/// Only active when USE_FAKE_EXTERNAL_SERVICES=true AND the environment is Development.
/// </summary>
public static class FakeExternalServiceExtension
{
    public const string SwitchName = "USE_FAKE_EXTERNAL_SERVICES";

    public static IServiceCollection AddFakeExternalServicesIfEnabled(this IServiceCollection services, IWebHostEnvironment env)
    {
        var enabled = string.Equals(EnvHelper.Get(SwitchName), "true", StringComparison.OrdinalIgnoreCase);
        if (!enabled)
        {
            return services;
        }

        if (!env.IsDevelopment())
        {
            throw new InvalidOperationException($"{SwitchName}=true is only allowed in the Development environment.");
        }

        services.Replace(ServiceDescriptor.Scoped<IAmazonApiService, FakeAmazonApiService>());
        services.Replace(ServiceDescriptor.Scoped<IGoogleOcrService, FakeGoogleOcrService>());
        services.Replace(ServiceDescriptor.Scoped<ISpeech2TextService, FakeSpeech2TextService>());
        services.Replace(ServiceDescriptor.Scoped<ICustomApiClient, FakeCustomApiClient>());
        services.Replace(ServiceDescriptor.Scoped<IHttpClientService, FakeHttpClientService>());
        services.Replace(ServiceDescriptor.Scoped<IWeatherInfoService, FakeWeatherInfoService>());
        services.Replace(ServiceDescriptor.Scoped<ISmsService, FakeSmsService>());

        Console.WriteLine($"[{SwitchName}] AWS, Google, weather, ID-verification and SMS services are FAKED.");
        return services;
    }
}
