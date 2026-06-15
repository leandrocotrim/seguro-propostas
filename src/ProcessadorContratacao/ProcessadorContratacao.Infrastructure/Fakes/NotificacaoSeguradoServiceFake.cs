using Microsoft.Extensions.Logging;
using ProcessadorContratacao.Domain.Ports;

namespace ProcessadorContratacao.Infrastructure.Fakes;

// Adapter fake do port INotificacaoSeguradoService — demonstra o ponto de extensão
public class NotificacaoSeguradoServiceFake(ILogger<NotificacaoSeguradoServiceFake> logger) : INotificacaoSeguradoService
{
    public Task NotificarAsync(Guid propostaId, DateTime dataContratacao)
    {
        logger.LogInformation(
            "[FAKE] Notificando segurado da proposta {PropostaId}, contratada em {DataContratacao:O}",
            propostaId, dataContratacao);

        // TODO: Buscar e-mail e nome do segurado via PropostaService ou cadastro de clientes
        // TODO: Enviar e-mail de confirmação via SendGrid / Amazon SES
        // TODO: Enviar SMS de confirmação via Twilio

        return Task.CompletedTask;
    }
}
