namespace BookStore.Domain.Books;

/// <summary>
/// The bibliographic snapshot taken from the catalog when a book is added.
/// </summary>
public sealed record BibliographicInfo(
    string Title,
    string Author,
    string? Isbn,
    int? PublishedYear,
    string? CoverUrl,
    string OpenLibraryKey);
