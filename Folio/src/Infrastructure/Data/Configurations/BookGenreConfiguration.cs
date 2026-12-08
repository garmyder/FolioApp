// Folio.Infrastructure/Data/Config/BookGenreConfiguration.cs

using Folio.Core.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Folio.Infrastructure.Data.Configurations;

public sealed class BookGenreConfiguration : IEntityTypeConfiguration<BookGenre> {
    public void Configure(EntityTypeBuilder<BookGenre> b) {
        b.ToTable("BookGenres");

        b.HasKey(x => new { x.BookId, x.GenreId });

        b.HasOne(x => x.Book)
            .WithMany(x => x.Genres)
            .HasForeignKey(x => x.BookId);

        b.HasOne(x => x.Genre)
            .WithMany()
            .HasForeignKey(x => x.GenreId);
    }
}
