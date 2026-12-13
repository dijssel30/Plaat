using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Plaat.Db;

public sealed class PlaatContextFactory : IDesignTimeDbContextFactory<PlaatContext>
{
    public PlaatContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<PlaatContext>();

        const string connectionString = "Data Source=Plaat.db";

        optionsBuilder.UseSqlite(connectionString);

        return new PlaatContext(optionsBuilder.Options);
    }
}
