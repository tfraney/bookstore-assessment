using System.ComponentModel.DataAnnotations;

namespace BookStore.Infrastructure.Catalog.OpenLibrary;

public sealed class OpenLibraryOptions
{
    public const string SectionName = "OpenLibrary";

    [Required, Url]
    public string BaseUrl { get; set; } = "https://openlibrary.org/";

    /// <summary>Open Library asks API clients to identify themselves.</summary>
    [Required]
    public string UserAgent { get; set; } = "BookStoreAssessment/1.0";

    /// <summary>Upper bound for one search, including the retry.</summary>
    [Range(1, 60)]
    public int TimeoutSeconds { get; set; } = 10;
}
