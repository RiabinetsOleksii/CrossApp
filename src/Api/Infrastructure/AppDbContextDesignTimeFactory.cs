using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Api.Infrastructure;

// Guarantees that 'dotnet ef migrations add' and 'database update' point to
// the same SQLite file as the running API, regardless of current directory.
public sealed class AppDbContextDesignTimeFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var config = new ConfigurationBuilder()
            .SetBasePath(FindSolutionRoot(Directory.GetCurrentDirectory()))
            .AddJsonFile("src/Api/appsettings.json", optional: false)
            .AddJsonFile("src/Api/appsettings.Development.json", optional: true)
            .AddEnvironmentVariables()
            .Build();
        var cs = SqliteConnectionPath.Resolve(
            config.GetConnectionString("AppDb"), Directory.GetCurrentDirectory());
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(cs).Options;
        return new AppDbContext(options);
    }

    private static string FindSolutionRoot(string start)
    {
        var folder = new DirectoryInfo(Path.GetFullPath(start));
        while (folder is not null)
        {
            if (File.Exists(Path.Combine(folder.FullName, "CrossApp.slnx")))
                return folder.FullName;
            folder = folder.Parent;
        }
        throw new DirectoryNotFoundException("Could not locate CrossApp.slnx for EF tooling.");
    }
}
