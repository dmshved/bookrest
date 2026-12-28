namespace BookRest.Infrastructure.Data.Helpers;

internal static class PostgresLikeEscaper
{
    /// <summary>
    /// Escapes special characters for ILIKE in PostgreSQL.
    /// </summary>
    /// <param name="term">The term to escape.</param>
    /// <returns>The escaped version of <paramref name="term"/>.</returns>
    public static string Escape(string term)
    {
        return term.Replace(@"\", @"\\")
            .Replace(@"%", @"\%")
            .Replace(@"_", @"\_");
    }
}
