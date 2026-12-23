using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using MinistryLab.Data;

namespace MinistryLab.Services;

public sealed class IdentityDesignTimeFactory : IDesignTimeDbContextFactory<WorkshopIdentityDbContext>
{
    public WorkshopIdentityDbContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: true)
            .AddEnvironmentVariables()
            .Build();
        var connectionString = configuration.GetConnectionString("MinistryLab")
            ?? throw new InvalidOperationException("ConnectionStrings:MinistryLab is required to generate Identity migrations.");
        var options = new DbContextOptionsBuilder<WorkshopIdentityDbContext>()
            .UseSqlServer(connectionString)
            .Options;
        return new WorkshopIdentityDbContext(options);
    }
}
