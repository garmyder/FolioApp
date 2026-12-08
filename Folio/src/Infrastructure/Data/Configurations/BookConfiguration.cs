// Configurations/BookConfiguration.cs

using Folio.Core.Domain;
using Folio.Formats.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Folio.Infrastructure.Data.Configurations;

internal sealed class BookConfiguration : IEntityTypeConfiguration<Book> {
    public void Configure(EntityTypeBuilder<Book> b) {
        b.HasKey(x => x.BookId);

        b.Property(x => x.Title).IsRequired().HasMaxLength(500);
        b.Property(x => x.FilePath).IsRequired().HasMaxLength(1000);
        // Stored as the lowercase format code ("fb2", "epub"); From() also accepts legacy enum names ("Fb2").
        b.Property(x => x.Format)
            .HasConversion(format => format.Code, code => FormatId.From(code))
            .HasMaxLength(10);
        b.Property(x => x.SeriesNumber).HasMaxLength(20);
        b.Property(x => x.Published).HasMaxLength(50);

        // Non-unique: ImportSession tolerates pre-existing duplicate hashes. Serves the dropbox duplicate check.
        b.HasIndex(x => x.FileHash);

        b.HasOne(x => x.Series)
            .WithMany(x => x.Books)
            .HasForeignKey(x => x.SeriesId)
            .OnDelete(DeleteBehavior.SetNull);

        b.HasMany(x => x.Genres)
            .WithOne(x => x.Book)
            .HasForeignKey(x => x.BookId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasOne(x => x.Language)
            .WithMany(x => x.Books)
            .HasForeignKey(x => x.LanguageId)
            .OnDelete(DeleteBehavior.SetNull);

        b.HasMany(x => x.Authors)
            .WithMany(x => x.Books)
            .UsingEntity("BookAuthors");

        b.HasMany(x => x.Tags)
            .WithMany(x => x.Books)
            .UsingEntity("BookTags");

        b.Navigation(b => b.BookCollections)
            .HasField("_bookCollections")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
