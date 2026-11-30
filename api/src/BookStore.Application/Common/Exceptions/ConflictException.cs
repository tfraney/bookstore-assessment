namespace BookStore.Application.Common.Exceptions;

/// <summary>The request is valid but clashes with existing state (e.g. a duplicate book).</summary>
public sealed class ConflictException(string message) : Exception(message);
