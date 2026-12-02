using System.ComponentModel.DataAnnotations;
using RetroConsoles.Api.Domain;

namespace RetroConsoles.Api.Contracts;

// Used for both POST (create) and PUT (full replace, including moving to another manufacturer).
// Value types are nullable so that a missing field fails [Required] instead of defaulting to 0.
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
