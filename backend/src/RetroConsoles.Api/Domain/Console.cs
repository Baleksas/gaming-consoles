namespace RetroConsoles.Api.Domain;

// Named after the domain; referenced with its namespace where System.Console could clash.
public class Console
{
    public const int NameMaxLength = 100;

    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;

    // First release in any region.
    public int ReleaseYear { get; set; }

    public long UnitsSold { get; set; }

    public int ManufacturerId { get; set; }
    public Manufacturer Manufacturer { get; set; } = null!;
}
