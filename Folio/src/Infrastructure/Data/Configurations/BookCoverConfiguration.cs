// src/Infrastructure/Data/Configurations/BookCoverConfiguration.cs

using Folio.Core.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Folio.Infrastructure.Data.Configurations;

/// <summary>
/// Table splitting: BookCover shares the "Books" table and primary key with Book.
/// Applied automatically via ApplyConfigurationsFromAssembly in LibraryDbContext.
/// </summary>
internal sealed class BookCoverConfiguration : IEntityTypeConfiguration<BookCover> {
    public void Configure(EntityTypeBuilder<BookCover> builder) {
        builder.ToTable("Books");
        builder.HasKey(bc => bc.BookId);

        builder.HasOne<Book>()
            .WithOne(b => b.CoverInfo)
            .HasForeignKey<BookCover>(bc => bc.BookId);
    }
}
