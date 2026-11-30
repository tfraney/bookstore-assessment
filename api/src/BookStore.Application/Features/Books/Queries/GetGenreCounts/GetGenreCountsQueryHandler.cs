using BookStore.Application.Abstractions.Messaging;
using BookStore.Domain.Books;

namespace BookStore.Application.Features.Books.Queries.GetGenreCounts;

internal sealed class GetGenreCountsQueryHandler(IBookRepository books)
    : IRequestHandler<GetGenreCountsQuery, IReadOnlyList<GenreCountResponse>>
{
    public async Task<IReadOnlyList<GenreCountResponse>> Handle(
        GetGenreCountsQuery query,
        CancellationToken cancellationToken)
    {
        var counts = await books.CountByGenreAsync(cancellationToken);

        // Return every genre, including empty ones, so the filter list is stable.
        return Enum.GetValues<Genre>()
            .Select(genre => new GenreCountResponse(genre, counts.GetValueOrDefault(genre)))
            .ToList();
    }
}
