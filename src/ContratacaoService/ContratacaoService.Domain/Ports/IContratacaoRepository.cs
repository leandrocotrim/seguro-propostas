using ContratacaoService.Domain.Entities;

namespace ContratacaoService.Domain.Ports;

public interface IContratacaoRepository
{
    Task<Contratacao?> ObterPorPropostaIdAsync(Guid propostaId);
    Task AdicionarAsync(Contratacao contratacao);
}
