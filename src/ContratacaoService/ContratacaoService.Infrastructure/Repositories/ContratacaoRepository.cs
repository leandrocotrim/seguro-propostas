using ContratacaoService.Domain.Entities;
using ContratacaoService.Domain.Ports;
using ContratacaoService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ContratacaoService.Infrastructure.Repositories;

public class ContratacaoRepository(ContratacaoDbContext context) : IContratacaoRepository
{
    public async Task<Contratacao?> ObterPorPropostaIdAsync(Guid propostaId) =>
        await context.Contratacoes.FirstOrDefaultAsync(c => c.PropostaId == propostaId);

    public async Task AdicionarAsync(Contratacao contratacao)
    {
        await context.Contratacoes.AddAsync(contratacao);
        await context.SaveChangesAsync();
    }
}
