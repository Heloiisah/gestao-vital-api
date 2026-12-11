using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace GestaoVital.Persistence;

public sealed class DesignTimeFactory : IDesignTimeDbContextFactory<HospitalDbContext>
{
    public HospitalDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<HospitalDbContext>()
            .UseMySql("Server=localhost;Database=gestaovital;User=app;Password=design-time", new MySqlServerVersion(new Version(8, 4, 0)))
            .Options;
        return new HospitalDbContext(options);
    }
}
