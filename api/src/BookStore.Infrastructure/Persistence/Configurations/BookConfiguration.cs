using BookStore.Domain.Books;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BookStore.Infrastructure.Persistence.Configurations;

internal sealed class BookConfiguration : IEntityTypeConfiguration<Book>
{
    public void Configure(EntityTypeBuilder<Book> builder)
    {
        builder.ToTable("Books");
        builder.HasKey(b => b.Id);

        // NOCASE so sorting by title/author is alphabetical rather than by byte value.
        builder.Property(b => b.Title).HasMaxLength(500).UseCollation("NOCASE").IsRequired();
        builder.Property(b => b.Author).HasMaxLength(500).UseCollation("NOCASE").IsRequired();
        builder.Property(b => b.Isbn).HasMaxLength(13);
        builder.Property(b => b.CoverUrl).HasMaxLength(300);
        builder.Property(b => b.OpenLibraryKey).HasMaxLength(64).IsRequired();
        builder.Property(b => b.Description).HasMaxLength(4000);

        // Stored by name so the data stays readable and reordering the enum is safe.
        builder.Property(b => b.Genre).HasConversion<string>().HasMaxLength(32);

        // SQLite has no decimal type, and EF stores decimals as TEXT, which sorts
        // incorrectly ("10.00" < "9.00"). Whole cents in an INTEGER column keep
        // money exact and make ORDER BY Price numeric.
        builder.Property(b => b.Price)
            .HasColumnName("PriceCents")
            .HasConversion(price => (long)(price * 100m), cents => cents / 100m);

        // Duplicate detection: the same Open Library work can only be stocked once.
        builder.HasIndex(b => b.OpenLibraryKey).IsUnique();
        builder.HasIndex(b => b.Isbn);
        builder.HasIndex(b => b.Genre);
    }
}
