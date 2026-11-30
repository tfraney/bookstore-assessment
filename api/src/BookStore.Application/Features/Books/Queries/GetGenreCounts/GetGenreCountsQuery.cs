using BookStore.Application.Abstractions.Messaging;
using BookStore.Domain.Books;

namespace BookStore.Application.Features.Books.Queries.GetGenreCounts;

/// <summary>Book count for every genre in the controlled list. Powers the header filter.</summary>
public sealed record GetGenreCountsQuery : IQuery<IReadOnlyList<GenreCountResponse>>;

public sealed record GenreCountResponse(Genre Genre, int Count);
