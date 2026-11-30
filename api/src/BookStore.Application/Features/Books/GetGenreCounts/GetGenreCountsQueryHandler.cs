using BookStore.Application.Abstractions.Messaging;
using BookStore.Application.Abstractions.Persistence;
using BookStore.Domain.Books;

namespace BookStore.Application.Features.Books.GetGenreCounts;

internal sealed class GetGenreCountsQueryHandler(IBookStatistics statistics)
    : IRequestHandler<GetGenreCountsQuery, IReadOnlyList<GenreCountResponse>>
{
    public async Task<IReadOnlyList<GenreCountResponse>> Handle(
        GetGenreCountsQuery query,
        CancellationToken cancellationToken)
    {
        var counts = await statistics.CountBooksByGenreAsync(cancellationToken);

        // Return every genre, including empty ones, so the filter list is stable.
        return Enum.GetValues<Genre>()
            .Select(genre => new GenreCountResponse(genre, counts.GetValueOrDefault(genre)))
            .ToList();
    }
}
