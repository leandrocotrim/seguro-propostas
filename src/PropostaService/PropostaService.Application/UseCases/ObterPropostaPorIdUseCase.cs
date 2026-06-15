using PropostaService.Application.DTOs;
using PropostaService.Domain.Common;
using PropostaService.Domain.Entities;
using PropostaService.Domain.Ports;

namespace PropostaService.Application.UseCases;

public class ObterPropostaPorIdUseCase(IPropostaRepository repository)
{
    public async Task<Result<PropostaDto>> ExecutarAsync(Guid id)
    {
        var proposta = await repository.ObterPorIdAsync(id);

        if (proposta is null)
        {
            return Result<PropostaDto>.Falha("Proposta não encontrada.", TipoErro.NaoEncontrado);
        }

        return Result<PropostaDto>.Ok(MapToDto(proposta));
    }

    private static PropostaDto MapToDto(Proposta p) =>
        new(p.Id, p.NomeSegurado, p.TipoSeguro, p.ValorProposto, p.Status.ToString(), p.DataCriacao);
}
