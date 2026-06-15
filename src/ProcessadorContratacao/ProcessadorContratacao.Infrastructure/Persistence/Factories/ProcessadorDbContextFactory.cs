using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ProcessadorContratacao.Infrastructure.Persistence.Factories;

public class ProcessadorDbContextFactory : IDesignTimeDbContextFactory<ProcessadorDbContext>
{
    public ProcessadorDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? "Host=localhost;Port=5434;Database=processador;Username=postgres;Password=postgres";

        var options = new DbContextOptionsBuilder<ProcessadorDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new ProcessadorDbContext(options);
    }
}
