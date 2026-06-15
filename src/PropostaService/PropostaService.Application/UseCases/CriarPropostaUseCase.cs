using Microsoft.Extensions.Logging;
using PropostaService.Application.DTOs;
using PropostaService.Domain.Common;
using PropostaService.Domain.Entities;
using PropostaService.Domain.Ports;

namespace PropostaService.Application.UseCases;

public class CriarPropostaUseCase(
    IPropostaRepository repository,
    ILogger<CriarPropostaUseCase> logger)
{
    public async Task<Result<PropostaDto>> ExecutarAsync(CriarPropostaCommand command)
    {
        if (string.IsNullOrWhiteSpace(command.NomeSegurado))
        {
            logger.LogWarning("Validação falhou | Campo: NomeSegurado | Motivo: obrigatório");
            return Result<PropostaDto>.Falha("Nome do segurado é obrigatório.");
        }

        if (string.IsNullOrWhiteSpace(command.TipoSeguro))
        {
            logger.LogWarning("Validação falhou | Campo: TipoSeguro | Motivo: obrigatório");
            return Result<PropostaDto>.Falha("Tipo de seguro é obrigatório.");
        }

        if (command.ValorProposto <= 0)
        {
            logger.LogWarning(
                "Validação falhou | Campo: ValorProposto | Valor: {Valor} | Motivo: deve ser maior que zero",
                command.ValorProposto);
            return Result<PropostaDto>.Falha("Valor proposto deve ser maior que zero.");
        }

        var proposta = new Proposta(command.NomeSegurado, command.TipoSeguro, command.ValorProposto);
        await repository.AdicionarAsync(proposta);

        logger.LogInformation(
            "Proposta criada | Id: {Id} | NomeSegurado: {NomeSegurado} | TipoSeguro: {TipoSeguro} | Valor: {Valor} | Status: {Status}",
            proposta.Id, proposta.NomeSegurado, proposta.TipoSeguro, proposta.ValorProposto, proposta.Status);

        return Result<PropostaDto>.Ok(MapToDto(proposta));
    }

    private static PropostaDto MapToDto(Proposta p) =>
        new(p.Id, p.NomeSegurado, p.TipoSeguro, p.ValorProposto, p.Status.ToString(), p.DataCriacao);
}
