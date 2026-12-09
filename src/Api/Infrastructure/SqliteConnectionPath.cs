using Microsoft.Data.Sqlite;

namespace Api.Infrastructure;

public static class SqliteConnectionPath
{
    public static string Resolve(string? configuredConnectionString, string contentRootPath)
    {
        var raw = configuredConnectionString ?? "Data Source=data/app.db";
        var builder = new SqliteConnectionStringBuilder(raw);
        if (string.IsNullOrWhiteSpace(builder.DataSource))
            throw new InvalidOperationException("ConnectionStrings:AppDb must set Data Source.");

        if (!string.Equals(builder.DataSource, ":memory:", StringComparison.OrdinalIgnoreCase))
        {
            var filePath = builder.DataSource;
            if (!Path.IsPathRooted(filePath))
            {
                // Start at ContentRootPath, walk upwards to CrossApp.slnx.
                // Works when running from the solution root or from src/Api.
                var baseDirectory = FindSolutionRoot(contentRootPath);
                filePath = Path.GetFullPath(Path.Combine(baseDirectory,
                    filePath.Replace('/', Path.DirectorySeparatorChar)));
            }

            var parent = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrWhiteSpace(parent)) Directory.CreateDirectory(parent);
            builder.DataSource = filePath;
        }
        return builder.ConnectionString;
    }

    private static string FindSolutionRoot(string start)
    {
        var directory = new DirectoryInfo(Path.GetFullPath(start));
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "CrossApp.slnx")))
                return directory.FullName;
            directory = directory.Parent;
        }
        return Path.GetFullPath(start);
    }
}
