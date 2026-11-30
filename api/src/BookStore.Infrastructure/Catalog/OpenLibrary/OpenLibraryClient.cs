using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using BookStore.Application.Abstractions.Catalog;
using Microsoft.Extensions.Logging;

namespace BookStore.Infrastructure.Catalog.OpenLibrary;

/// <summary>
/// <see cref="IBookCatalog"/> backed by the Open Library Search API. Timeouts and
/// a single retry come from the resilience handler configured in DI; this class
/// turns every failure into <see cref="CatalogUnavailableException"/> and maps
/// the wire format to <see cref="CatalogBook"/>.
/// </summary>
internal sealed partial class OpenLibraryClient(
    HttpClient httpClient,
    ILogger<OpenLibraryClient> logger) : IBookCatalog
{
    private const string Fields = "key,title,author_name,first_publish_year,isbn,cover_i";
    private const string CoversBaseUrl = "https://covers.openlibrary.org";

    public async Task<CatalogSearchResult> SearchAsync(
        string query,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var url = BuildSearchUrl(query, page, pageSize);
        var stopwatch = Stopwatch.StartNew();

        OpenLibrarySearchResponse? response;
        try
        {
            response = await httpClient.GetFromJsonAsync<OpenLibrarySearchResponse>(url, cancellationToken);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            // Covers HTTP errors, timeouts, an open circuit and malformed JSON.
            // A cancelled caller is not a catalog failure, so that is rethrown as is.
            logger.LogWarning(
                ex,
                "Open Library search for {CatalogQuery} failed after {ElapsedMs} ms",
                query,
                stopwatch.ElapsedMilliseconds);
            throw new CatalogUnavailableException("The book catalog is unavailable. Please try again shortly.", ex);
        }

        var items = (response?.Docs ?? [])
            .Select(Map)
            .OfType<CatalogBook>()
            .ToList();

        logger.LogInformation(
            "Open Library search for {CatalogQuery} returned {ResultCount} of {TotalCount} in {ElapsedMs} ms",
            query,
            items.Count,
            response?.NumFound ?? 0,
            stopwatch.ElapsedMilliseconds);

        return new CatalogSearchResult(items, response?.NumFound ?? 0);
    }

    private static string BuildSearchUrl(string query, int page, int pageSize)
    {
        // A term that looks like an ISBN is searched as one; anything else is a
        // general query that Open Library matches against title and author.
        var compact = NonIsbnCharacters().Replace(query, string.Empty).ToUpperInvariant();
        var criteria = IsIsbn(compact)
            ? $"isbn={compact}"
            : $"q={Uri.EscapeDataString(query)}";

        return $"search.json?{criteria}&fields={Fields}&page={page}&limit={pageSize}";
    }

    private static CatalogBook? Map(OpenLibraryDoc doc)
    {
        if (string.IsNullOrWhiteSpace(doc.Key) || string.IsNullOrWhiteSpace(doc.Title))
        {
            return null;
        }

        var isbn = PickIsbn(doc.Isbn);
        var author = doc.AuthorName is { Count: > 0 }
            ? string.Join(", ", doc.AuthorName.Where(a => !string.IsNullOrWhiteSpace(a)).Distinct())
            : "Unknown";

        return new CatalogBook(
            doc.Key.Trim(),
            doc.Title.Trim(),
            author,
            isbn,
            doc.FirstPublishYear,
            BuildCoverUrl(doc.CoverId, isbn));
    }

    /// <summary>Prefers the first ISBN-13 (the modern form), otherwise the first valid ISBN-10.</summary>
    private static string? PickIsbn(IReadOnlyList<string>? isbns)
    {
        var valid = (isbns ?? [])
            .Select(i => NonIsbnCharacters().Replace(i, string.Empty).ToUpperInvariant())
            .Where(IsIsbn)
            .ToList();

        return valid.FirstOrDefault(i => i.Length == 13) ?? valid.FirstOrDefault();
    }

    private static string? BuildCoverUrl(long? coverId, string? isbn)
    {
        // Only the URL is stored; the image itself is never downloaded.
        if (coverId is > 0)
        {
            return $"{CoversBaseUrl}/b/id/{coverId}-M.jpg";
        }

        return isbn is null ? null : $"{CoversBaseUrl}/b/isbn/{isbn}-M.jpg";
    }

    private static bool IsIsbn(string value) => IsbnPattern().IsMatch(value);

    [GeneratedRegex(@"^(\d{9}[\dX]|\d{13})$")]
    private static partial Regex IsbnPattern();

    [GeneratedRegex(@"[\s-]")]
    private static partial Regex NonIsbnCharacters();
}
