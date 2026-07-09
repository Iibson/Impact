using System.Net.Http.Json;
using System.Text.Json;

namespace Impact.IntegrationTests.Infrastructure;

internal static class JsonHttp
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    public static Task<T?> GetJsonAsync<T>(this HttpClient client, string url) =>
        client.GetFromJsonAsync<T>(url, Options);
}
