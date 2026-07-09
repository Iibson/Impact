namespace Impact.Infrastructure.Services;

/// <summary>Centralized, collision-free cache key construction.</summary>
internal static class CacheKeys
{
    public const string Authors = "wl:authors";

    public static string BookDetail(string slug) => $"wl:book:{slug}";

    public static string BookList(string? author, string? epoch, string? genre, string? kind) =>
        $"wl:books:a={Norm(author)}:e={Norm(epoch)}:g={Norm(genre)}:k={Norm(kind)}";

    private static string Norm(string? value) =>
        string.IsNullOrWhiteSpace(value) ? "*" : value.Trim().ToLowerInvariant();
}
