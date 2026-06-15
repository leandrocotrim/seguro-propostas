using Microsoft.Extensions.Logging;
using ProcessadorContratacao.Application.DTOs;
using ProcessadorContratacao.Domain.Entities;
using ProcessadorContratacao.Domain.Ports;

namespace ProcessadorContratacao.Application.UseCases;

public class ProcessarContratacaoUseCase(
    IRegistroContratacaoRepository repository,
    IApoliceService apoliceService,
    INotificacaoSeguradoService notificacaoService,
    ILogger<ProcessarContratacaoUseCase> logger)
{
    public async Task ExecutarAsync(ContratacaoMensagemDto mensagem)
    {
        logger.LogInformation(
            "Iniciando processamento | ContratacaoId: {Id} | PropostaId: {PropostaId} | DataContratacao: {DataContratacao}",
            mensagem.Id, mensagem.PropostaId, mensagem.DataContratacao);

        var jaProcessado = await repository.ExisteAsync(mensagem.Id);
        if (jaProcessado)
        {
            logger.LogWarning(
                "Mensagem duplicada ignorada | ContratacaoId: {Id} já consta no banco.",
                mensagem.Id);
            return;
        }

        var registro = new RegistroContratacao(mensagem.Id, mensagem.PropostaId, mensagem.DataContratacao);
        await repository.AdicionarAsync(registro);

        logger.LogInformation(
            "Registro persistido | ContratacaoId: {Id} | RegistroId: {RegistroId}",
            mensagem.Id, registro.Id);

        logger.LogInformation("Emitindo apólice | ContratacaoId: {Id}", mensagem.Id);
        await apoliceService.EmitirAsync(mensagem.Id, mensagem.PropostaId);

        logger.LogInformation("Notificando segurado | PropostaId: {PropostaId}", mensagem.PropostaId);
        await notificacaoService.NotificarAsync(mensagem.PropostaId, mensagem.DataContratacao);

        logger.LogInformation("Contratação {Id} processada com sucesso.", mensagem.Id);
    }
}
