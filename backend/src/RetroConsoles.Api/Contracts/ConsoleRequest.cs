using System.ComponentModel.DataAnnotations;
using RetroConsoles.Api.Domain;

namespace RetroConsoles.Api.Contracts;

// Nullable value types make missing required fields fail validation instead of defaulting to 0.
public class ConsoleRequest
{
    [Required]
    [StringLength(Domain.Console.NameMaxLength)]
    public string Name { get; init; } = string.Empty;

    [Required]
    public int? ManufacturerId { get; init; }

    [Required]
    [Range(YearLimits.Min, YearLimits.Max)]
    public int? ReleaseYear { get; init; }

    [Required]
    [Range(typeof(long), "0", "9223372036854775807")]
    public long? UnitsSold { get; init; }
}
