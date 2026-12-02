namespace RetroConsoles.Api.Domain;

public class Manufacturer
{
    public const int NameMaxLength = 100;
    public const int CountryMaxLength = 100;
    public const int HeadquartersCityMaxLength = 100;

    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public string HeadquartersCity { get; set; } = string.Empty;
    public int FoundedYear { get; set; }
    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }

    public List<Console> Consoles { get; set; } = [];
}
