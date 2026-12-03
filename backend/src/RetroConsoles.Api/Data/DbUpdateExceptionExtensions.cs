using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace RetroConsoles.Api.Data;

public static class DbUpdateExceptionExtensions
{
    // SQL Server unique-key errors.
    public static bool IsUniqueConstraintViolation(this DbUpdateException exception) =>
        exception.InnerException is SqlException { Number: 2601 or 2627 };
    // SQL Server raises error 547 for both foreign-key and CHECK violations. FK messages say
    // "FOREIGN KEY" (insert/update) or "REFERENCE constraint" (delete); CHECK ones don't.
    public static bool IsForeignKeyViolation(this DbUpdateException exception) =>
        exception.InnerException is SqlException { Number: 547 } sql
        && (sql.Message.Contains("FOREIGN KEY", StringComparison.OrdinalIgnoreCase)
            || sql.Message.Contains("REFERENCE constraint", StringComparison.OrdinalIgnoreCase));
}
