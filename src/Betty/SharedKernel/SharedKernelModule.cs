using Betty.SharedKernel.Currencies;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Betty.SharedKernel;

public static class SharedKernelModule
{
    /// <summary>Registers the validated <see cref="CurrencyCatalog"/>.</summary>
    public static IServiceCollection AddSharedKernel(this IServiceCollection services)
    {
        services.AddOptions<CurrencyCatalog>().BindConfiguration(CurrencyCatalog.SectionName).ValidateOnStart();
        services.AddSingleton<IValidateOptions<CurrencyCatalog>, CurrencyCatalogValidator>();
        services.AddSingleton(sp => sp.GetRequiredService<IOptions<CurrencyCatalog>>().Value);

        return services;
    }
}
