using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace PropostaService.Infrastructure.Persistence;

public class PropostaDbContextFactory : IDesignTimeDbContextFactory<PropostaDbContext>
{
    public PropostaDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? "Host=localhost;Port=5432;Database=propostas;Username=postgres;Password=postgres";

        var options = new DbContextOptionsBuilder<PropostaDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new PropostaDbContext(options);
    }
}
