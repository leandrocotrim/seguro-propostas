using Microsoft.EntityFrameworkCore;
using ProcessadorContratacao.Domain.Entities;
using ProcessadorContratacao.Domain.Ports;

namespace ProcessadorContratacao.Infrastructure.Persistence.Repositories;

// Adapter do port IRegistroContratacaoRepository — implementa a persistência via EF Core
public class RegistroContratacaoRepository(ProcessadorDbContext context) : IRegistroContratacaoRepository
{
    public async Task AdicionarAsync(RegistroContratacao registro)
    {
        await context.Registros.AddAsync(registro);
        await context.SaveChangesAsync();
    }

    public async Task<bool> ExisteAsync(Guid contratacaoId)
    {
        return await context.Registros.AnyAsync(r => r.ContratacaoId == contratacaoId);
    }
}
