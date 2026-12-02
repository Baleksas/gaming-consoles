namespace RetroConsoles.Api.Domain;

public class Manufacturer
{
    public const int NameMaxLength = 100;

    public int Id { get; set; }
    public required string Name { get; set; }
}
