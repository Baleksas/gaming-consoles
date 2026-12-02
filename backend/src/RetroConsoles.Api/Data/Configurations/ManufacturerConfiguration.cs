using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RetroConsoles.Api.Domain;

namespace RetroConsoles.Api.Data.Configurations;

public class ManufacturerConfiguration : IEntityTypeConfiguration<Manufacturer>
{
    public void Configure(EntityTypeBuilder<Manufacturer> builder)
    {
        builder.Property(m => m.Name)
            .IsRequired()
            .HasMaxLength(Manufacturer.NameMaxLength);

        builder.HasIndex(m => m.Name).IsUnique();

        builder.HasData(SeedData.Manufacturers);
    }
}
