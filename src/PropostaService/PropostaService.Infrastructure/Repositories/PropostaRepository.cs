using Microsoft.EntityFrameworkCore;
using PropostaService.Domain.Entities;
using PropostaService.Domain.Ports;
using PropostaService.Infrastructure.Persistence;

namespace PropostaService.Infrastructure.Repositories;

public class PropostaRepository(PropostaDbContext context) : IPropostaRepository
{
    public async Task<Proposta?> ObterPorIdAsync(Guid id) =>
        await context.Propostas.FindAsync(id);

    public async Task<IEnumerable<Proposta>> ListarAsync() =>
        await context.Propostas.AsNoTracking().ToListAsync();

    public async Task AdicionarAsync(Proposta proposta)
    {
        await context.Propostas.AddAsync(proposta);
        await context.SaveChangesAsync();
    }

    public async Task AtualizarAsync(Proposta proposta)
    {
        context.Propostas.Update(proposta);
        await context.SaveChangesAsync();
    }
}
