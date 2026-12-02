using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;

namespace RetroConsoles.Api.Contracts;

// Bound from the query string. Explicit names keep validation error keys camelCase, like
// body errors. Sort keys are checked against each service's whitelist.
public class ListQuery
{
    public const int SearchMaxLength = 100;

    [FromQuery(Name = "search")]
    [StringLength(SearchMaxLength)]
    public string? Search { get; init; }

    [FromQuery(Name = "sort")]
    public string? Sort { get; init; }

    [FromQuery(Name = "dir")]
    public string? Dir { get; init; }
}

public class ConsoleListQuery : ListQuery
{
    [FromQuery(Name = "manufacturerId")]
    public int? ManufacturerId { get; init; }
}
