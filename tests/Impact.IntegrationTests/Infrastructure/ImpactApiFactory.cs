using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using WireMock.Server;

namespace Impact.IntegrationTests.Infrastructure;

/// <summary>
/// Boots the real API in-memory with its upstream base URL pointed at a WireMock
/// server, so the whole pipeline (routing, controllers, resilience, caching,
/// mapping) is exercised end to end without touching the internet.
/// </summary>
public sealed class ImpactApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private WireMockServer _upstream = null!;

    public WireMockServer Upstream => _upstream;

    public Task InitializeAsync()
    {
        _upstream = WireMockServer.Start();
        UpstreamStubs.StubCatalog(_upstream, bookCount: 50);
        UpstreamStubs.StubAuthors(_upstream);
        return Task.CompletedTask;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("WolneLektury:BaseUrl", _upstream.Url!);
        builder.UseSetting("WolneLektury:MediaBaseUrl", "https://wolnelektury.pl/media/");
        builder.UseSetting("WolneLektury:EnrichmentConcurrency", "8");
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        _upstream.Stop();
        _upstream.Dispose();
        await DisposeAsync();
    }
}
