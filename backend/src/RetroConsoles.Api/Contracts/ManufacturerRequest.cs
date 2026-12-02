using System.ComponentModel.DataAnnotations;
using RetroConsoles.Api.Domain;

namespace RetroConsoles.Api.Contracts;

// Used for both POST (create) and PUT (full replace).
// Value types are nullable so that a missing field fails [Required] instead of defaulting to 0.
public class ManufacturerRequest
{
    [Required]
    [StringLength(Manufacturer.NameMaxLength)]
    public string Name { get; init; } = string.Empty;

    [Required]
    [StringLength(Manufacturer.CountryMaxLength)]
    public string Country { get; init; } = string.Empty;

    [Required]
    [StringLength(Manufacturer.HeadquartersCityMaxLength)]
    public string HeadquartersCity { get; init; } = string.Empty;

    [Required]
    [Range(YearLimits.Min, YearLimits.Max)]
    public int? FoundedYear { get; init; }

    [Required]
    [Range(-90.0, 90.0)]
    public decimal? Latitude { get; init; }

    [Required]
    [Range(-180.0, 180.0)]
    public decimal? Longitude { get; init; }
}
