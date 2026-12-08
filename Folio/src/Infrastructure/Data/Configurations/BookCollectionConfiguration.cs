// Folio.Infrastructure/Data/Configurations/BookCollectionConfiguration.cs

using Folio.Core.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Folio.Infrastructure.Data.Configurations;

public sealed class BookCollectionConfiguration : IEntityTypeConfiguration<BookCollection> {
    public void Configure(EntityTypeBuilder<BookCollection> builder) {
        builder.ToTable("BookCollections");

        // Composite primary key (Composite Key)
        builder.HasKey(bc => new { bc.BookId, bc.CollectionId });

        // Connection with the Book
        builder.HasOne(bc => bc.Book)
            .WithMany(b => b.BookCollections)
            .HasForeignKey(bc => bc.BookId)
            .OnDelete(DeleteBehavior.Cascade); // If a book is deleted, the record is also deleted from the collection

        // Connection with the Collection
        builder.HasOne(bc => bc.Collection)
            .WithMany(c => c.BookCollections)
            .HasForeignKey(bc => bc.CollectionId)
            .OnDelete(DeleteBehavior.Cascade); // If a collection is deleted, the books remain, but the link disappears
    }
}
