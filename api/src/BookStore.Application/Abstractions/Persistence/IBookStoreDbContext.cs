using BookStore.Domain.Books;
using Microsoft.EntityFrameworkCore;

namespace BookStore.Application.Abstractions.Persistence;

/// <summary>
/// The store's unit of work, implemented by the EF Core DbContext in Infrastructure.
/// </summary>
/// <remarks>
/// Handlers use <see cref="DbSet{TEntity}"/> directly rather than going through a
/// generic repository: DbContext already is a unit of work and DbSet already is a
/// repository, and each slice can shape its own query (projection, paging) without
/// a repository method per use case. The cost is an EF Core dependency in the
/// Application layer, which is an accepted trade-off here.
/// </remarks>
public interface IBookStoreDbContext
{
    DbSet<Book> Books { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
