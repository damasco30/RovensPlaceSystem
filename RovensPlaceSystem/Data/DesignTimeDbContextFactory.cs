using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace RovensPlaceSystem.Data;

public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<RovensPlaceDbContext>
{
    public RovensPlaceDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<RovensPlaceDbContext>()
            .UseSqlite("Data Source=RovensPlace.db")
            .Options;

        return new RovensPlaceDbContext(options);
    }
}
