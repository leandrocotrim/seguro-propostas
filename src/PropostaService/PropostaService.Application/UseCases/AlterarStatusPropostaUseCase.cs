using Microsoft.Extensions.Logging;
using PropostaService.Application.DTOs;
using PropostaService.Domain.Common;
using PropostaService.Domain.Entities;
using PropostaService.Domain.Ports;

namespace PropostaService.Application.UseCases;

public class AlterarStatusPropostaUseCase(
    IPropostaRepository repository,
    ILogger<AlterarStatusPropostaUseCase> logger)
{
    public async Task<Result<PropostaDto>> ExecutarAsync(AlterarStatusCommand command)
    {
        logger.LogInformation(
            "Alterando status | PropostaId: {Id} | NovoStatus: {NovoStatus}",
            command.Id, command.NovoStatus);

        var proposta = await repository.ObterPorIdAsync(command.Id);

        if (proposta is null)
        {
            logger.LogWarning("Proposta não encontrada | PropostaId: {Id}", command.Id);
            return Result<PropostaDto>.Falha("Proposta não encontrada.", TipoErro.NaoEncontrado);
        }

        var statusAnterior = proposta.Status;
        var resultado = proposta.AlterarStatus(command.NovoStatus);

        if (!resultado.Sucesso)
        {
            logger.LogWarning(
                "Transição de status inválida | PropostaId: {Id} | De: {De} | Para: {Para} | Motivo: {Motivo}",
                command.Id, statusAnterior, command.NovoStatus, resultado.Erro);
            return Result<PropostaDto>.Falha(resultado.Erro!);
        }

        await repository.AtualizarAsync(proposta);

        logger.LogInformation(
            "Status alterado | PropostaId: {Id} | De: {De} | Para: {Para}",
            command.Id, statusAnterior, proposta.Status);

        return Result<PropostaDto>.Ok(MapToDto(proposta));
    }

    private static PropostaDto MapToDto(Proposta p) =>
        new(p.Id, p.NomeSegurado, p.TipoSeguro, p.ValorProposto, p.Status.ToString(), p.DataCriacao);
}
