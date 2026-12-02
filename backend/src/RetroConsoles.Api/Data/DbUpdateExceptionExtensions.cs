using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace RetroConsoles.Api.Data;

public static class DbUpdateExceptionExtensions
{
    // SQL Server: 2601 = duplicate key in unique index, 2627 = unique/primary key constraint.
    public static bool IsUniqueConstraintViolation(this DbUpdateException exception) =>
        exception.InnerException is SqlException { Number: 2601 or 2627 };

    // SQL Server 547 = a FOREIGN KEY or CHECK constraint conflict. Only meaningful where a
    // CHECK can't be the cause, e.g. a DELETE blocked by rows that still reference it.
    public static bool IsReferenceConstraintViolation(this DbUpdateException exception) =>
        exception.InnerException is SqlException { Number: 547 };
}
