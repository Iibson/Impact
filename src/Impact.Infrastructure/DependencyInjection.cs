using Impact.Core.Abstractions;
using Impact.Infrastructure.Mapping;
using Impact.Infrastructure.Services;
using Impact.Infrastructure.WolneLektury;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Impact.Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the WolneLektury integration: options, a resilient typed client,
    /// hybrid caching, mapping and the application services.
    /// </summary>
    public static IServiceCollection AddWolneLekturyInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services
            .AddOptions<WolneLekturyOptions>()
            .Bind(configuration.GetSection(WolneLekturyOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton(sp =>
            sp.GetRequiredService<IOptions<WolneLekturyOptions>>().Value);

        services.AddSingleton<BookMapper>();

        // In-process hybrid cache (memory only by default; a distributed backing
        // store can be added later without touching call sites).
        services.AddHybridCache();

        // Typed client with the standard resilience pipeline: total timeout,
        // per-attempt timeout, retries with backoff+jitter, and a circuit breaker.
        services
            .AddHttpClient<IWolneLekturyClient, WolneLekturyClient>((sp, http) =>
            {
                var options = sp.GetRequiredService<IOptions<WolneLekturyOptions>>().Value;
                http.BaseAddress = new Uri(options.BaseUrl, UriKind.Absolute);
                http.Timeout = options.RequestTimeout;
                http.DefaultRequestHeaders.Add("Accept", "application/json");
            })
            .AddStandardResilienceHandler();

        services.AddScoped<IBookService, BookService>();
        services.AddScoped<IAuthorService, AuthorService>();

        return services;
    }
}
