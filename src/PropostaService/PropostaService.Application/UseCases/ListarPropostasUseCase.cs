using PropostaService.Application.DTOs;
using PropostaService.Domain.Common;
using PropostaService.Domain.Entities;
using PropostaService.Domain.Ports;

namespace PropostaService.Application.UseCases;

public class ListarPropostasUseCase(IPropostaRepository repository)
{
    public async Task<Result<IEnumerable<PropostaDto>>> ExecutarAsync()
    {
        var propostas = await repository.ListarAsync();
        return Result<IEnumerable<PropostaDto>>.Ok(propostas.Select(MapToDto));
    }

    private static PropostaDto MapToDto(Proposta p) =>
        new(p.Id, p.NomeSegurado, p.TipoSeguro, p.ValorProposto, p.Status.ToString(), p.DataCriacao);
}
