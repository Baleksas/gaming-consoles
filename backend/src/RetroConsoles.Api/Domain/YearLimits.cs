namespace RetroConsoles.Api.Domain;

// Shared by DTO validation and database constraints; future-year checks belong in services.
public static class YearLimits
{
    public const int Min = 1850;
    public const int Max = 2100;
}
