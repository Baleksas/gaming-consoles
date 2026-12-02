namespace RetroConsoles.Api.Domain;

// Static sanity range shared by DTO validation and DB CHECK constraints.
// "Not in the future" is a service-layer rule because it depends on the current date.
public static class YearLimits
{
    public const int Min = 1850;
    public const int Max = 2100;
}
