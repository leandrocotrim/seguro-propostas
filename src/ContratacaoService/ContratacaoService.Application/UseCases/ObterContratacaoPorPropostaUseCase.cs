using ContratacaoService.Application.DTOs;
using ContratacaoService.Domain.Common;
using ContratacaoService.Domain.Ports;

namespace ContratacaoService.Application.UseCases;

public class ObterContratacaoPorPropostaUseCase(IContratacaoRepository repository)
{
    public async Task<Result<ContratacaoDto>> ExecutarAsync(Guid propostaId)
    {
        var contratacao = await repository.ObterPorPropostaIdAsync(propostaId);

        if (contratacao is null)
        {
            return Result<ContratacaoDto>.Falha("Contratação não encontrada para esta proposta.", TipoErro.NaoEncontrado);
        }

        return Result<ContratacaoDto>.Ok(new ContratacaoDto(contratacao.Id, contratacao.PropostaId, contratacao.DataContratacao));
    }
}
