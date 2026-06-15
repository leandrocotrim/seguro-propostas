using Microsoft.EntityFrameworkCore;
using ProcessadorContratacao.Domain.Entities;

namespace ProcessadorContratacao.Infrastructure.Persistence;

public class ProcessadorDbContext(DbContextOptions<ProcessadorDbContext> options) : DbContext(options)
{
    public DbSet<RegistroContratacao> Registros => Set<RegistroContratacao>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ProcessadorDbContext).Assembly);
    }
}
