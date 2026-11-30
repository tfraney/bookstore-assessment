namespace BookStore.Application.Abstractions.Catalog;

/// <summary>The external catalog could not answer. Maps to HTTP 503 at the API edge.</summary>
public sealed class CatalogUnavailableException(string message, Exception? innerException = null)
    : Exception(message, innerException);
