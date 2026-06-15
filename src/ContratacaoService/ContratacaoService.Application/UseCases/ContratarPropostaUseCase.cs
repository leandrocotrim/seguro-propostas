using ContratacaoService.Application.DTOs;
using ContratacaoService.Domain.Common;
using ContratacaoService.Domain.Entities;
using ContratacaoService.Domain.Events;
using ContratacaoService.Domain.Ports;
using Microsoft.Extensions.Logging;

namespace ContratacaoService.Application.UseCases;

public class ContratarPropostaUseCase(
    IContratacaoRepository contratacaoRepository,
    IPropostaServiceClient propostaClient,
    IEventoContratacaoPublisher eventoPublisher,
    ILogger<ContratarPropostaUseCase> logger)
{
    public async Task<Result<ContratacaoDto>> ExecutarAsync(ContratarPropostaCommand command)
    {
        logger.LogInformation(
            "Iniciando contratação | PropostaId: {PropostaId}", command.PropostaId);

        logger.LogInformation(
            "Consultando PropostaService | PropostaId: {PropostaId}", command.PropostaId);

        PropostaExternaDto? proposta;
        try
        {
            proposta = await propostaClient.ObterPropostaPorIdAsync(command.PropostaId);
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex,
                "PropostaService indisponível | PropostaId: {PropostaId}", command.PropostaId);
            return Result<ContratacaoDto>.Falha(
                "Não foi possível verificar o status da proposta. Tente novamente.",
                TipoErro.ServicoIndisponivel);
        }

        if (proposta is null)
        {
            logger.LogWarning(
                "Proposta não encontrada no PropostaService | PropostaId: {PropostaId}", command.PropostaId);
            return Result<ContratacaoDto>.Falha("Proposta não encontrada.", TipoErro.NaoEncontrado);
        }

        logger.LogInformation(
            "PropostaService respondeu | PropostaId: {PropostaId} | Status: {Status}",
            command.PropostaId, proposta.Status);

        if (proposta.Status != "Aprovada")
        {
            logger.LogWarning(
                "Contratação rejeitada | PropostaId: {PropostaId} | Status: {Status} | Motivo: proposta não aprovada",
                command.PropostaId, proposta.Status);
            return Result<ContratacaoDto>.Falha(
                $"Proposta não está aprovada. Status atual: {proposta.Status}");
        }

        var existente = await contratacaoRepository.ObterPorPropostaIdAsync(command.PropostaId);

        if (existente is not null)
        {
            logger.LogWarning(
                "Contratação rejeitada | PropostaId: {PropostaId} | Motivo: proposta já contratada | ContratacaoId existente: {ContratacaoId}",
                command.PropostaId, existente.Id);
            return Result<ContratacaoDto>.Falha("Proposta já foi contratada.");
        }

        var contratacao = new Contratacao(command.PropostaId);
        await contratacaoRepository.AdicionarAsync(contratacao);

        logger.LogInformation(
            "Contratação persistida | ContratacaoId: {Id} | PropostaId: {PropostaId} | DataContratacao: {Data}",
            contratacao.Id, contratacao.PropostaId, contratacao.DataContratacao);

        var evento = new ContratacaoEfetivadaEvento(
            contratacao.Id,
            contratacao.PropostaId,
            contratacao.DataContratacao);

        logger.LogInformation(
            "Publicando evento no Kafka | ContratacaoId: {Id} | Tópico: contratacoes-efetivadas",
            contratacao.Id);

        await eventoPublisher.PublicarAsync(evento);

        logger.LogInformation(
            "Contratação concluída com sucesso | ContratacaoId: {Id} | PropostaId: {PropostaId}",
            contratacao.Id, contratacao.PropostaId);

        return Result<ContratacaoDto>.Ok(new ContratacaoDto(
            contratacao.Id,
            contratacao.PropostaId,
            contratacao.DataContratacao));
    }
}
