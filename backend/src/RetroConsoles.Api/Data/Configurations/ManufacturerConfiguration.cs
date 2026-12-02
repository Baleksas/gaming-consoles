using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RetroConsoles.Api.Domain;

namespace RetroConsoles.Api.Data.Configurations;

public class ManufacturerConfiguration : IEntityTypeConfiguration<Manufacturer>
{
    public void Configure(EntityTypeBuilder<Manufacturer> builder)
    {
        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "CK_Manufacturers_FoundedYear",
                $"[FoundedYear] BETWEEN {YearLimits.Min} AND {YearLimits.Max}");
            table.HasCheckConstraint("CK_Manufacturers_Latitude", "[Latitude] BETWEEN -90 AND 90");
            table.HasCheckConstraint("CK_Manufacturers_Longitude", "[Longitude] BETWEEN -180 AND 180");
        });

        builder.Property(m => m.Name)
            .IsRequired()
            .HasMaxLength(Manufacturer.NameMaxLength);

        builder.Property(m => m.Country)
            .IsRequired()
            .HasMaxLength(Manufacturer.CountryMaxLength);

        builder.Property(m => m.HeadquartersCity)
            .IsRequired()
            .HasMaxLength(Manufacturer.HeadquartersCityMaxLength);

        // 6 decimal places is ~0.1 m precision, more than enough for an HQ marker.
        builder.Property(m => m.Latitude).HasPrecision(9, 6);
        builder.Property(m => m.Longitude).HasPrecision(9, 6);

        builder.HasIndex(m => m.Name).IsUnique();

        builder.HasData(SeedData.Manufacturers);
    }
}
