using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RetroConsoles.Api.Domain;
using Console = RetroConsoles.Api.Domain.Console;

namespace RetroConsoles.Api.Data.Configurations;

public class ConsoleConfiguration : IEntityTypeConfiguration<Console>
{
    public void Configure(EntityTypeBuilder<Console> builder)
    {
        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "CK_Consoles_ReleaseYear",
                $"[ReleaseYear] BETWEEN {YearLimits.Min} AND {YearLimits.Max}");
            table.HasCheckConstraint("CK_Consoles_UnitsSold", "[UnitsSold] >= 0");
        });

        builder.Property(c => c.Name)
            .IsRequired()
            .HasMaxLength(Console.NameMaxLength);

        // Deleting a manufacturer that still has consoles must fail, never cascade.
        builder.HasOne(c => c.Manufacturer)
            .WithMany(m => m.Consoles)
            .HasForeignKey(c => c.ManufacturerId)
            .OnDelete(DeleteBehavior.Restrict);

        // Also serves as the index for the ManufacturerId foreign key.
        builder.HasIndex(c => new { c.ManufacturerId, c.Name }).IsUnique();

        builder.HasData(SeedData.Consoles);
    }
}
