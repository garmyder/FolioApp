// Folio.Infrastructure/Data/Configurations/SeriesConfiguration.cs

using Folio.Core.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Folio.Infrastructure.Data.Configurations;

internal sealed class SeriesConfiguration : IEntityTypeConfiguration<Series> {
    public void Configure(EntityTypeBuilder<Series> b) {
        b.HasKey(x => x.SeriesId);
        b.Property(x => x.SeriesName).IsRequired().HasMaxLength(300);
        b.Ignore(x => x.BooksCount); // computed, not stored
    }
}
