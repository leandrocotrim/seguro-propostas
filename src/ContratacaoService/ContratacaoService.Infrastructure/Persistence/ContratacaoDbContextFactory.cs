using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ContratacaoService.Infrastructure.Persistence;

public class ContratacaoDbContextFactory : IDesignTimeDbContextFactory<ContratacaoDbContext>
{
    public ContratacaoDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? "Host=localhost;Port=5432;Database=contratacoes;Username=postgres;Password=postgres";

        var options = new DbContextOptionsBuilder<ContratacaoDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new ContratacaoDbContext(options);
    }
}
