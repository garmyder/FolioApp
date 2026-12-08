// Folio.Infrastructure/Data/Configurations/CollectionConfiguration.cs

using Folio.Core.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Folio.Infrastructure.Data.Configurations;

public sealed class CollectionConfiguration : IEntityTypeConfiguration<Collection> {
    public void Configure(EntityTypeBuilder<Collection> builder) {
        builder.ToTable("Collections");

        builder.HasKey(c => c.CollectionId);

        builder.Property(c => c.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(c => c.Description)
            .HasMaxLength(500);

        builder.Property(c => c.CreatedDate)
            .IsRequired();

        builder.Navigation(c => c.BookCollections)
            .HasField("_bookCollections")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
