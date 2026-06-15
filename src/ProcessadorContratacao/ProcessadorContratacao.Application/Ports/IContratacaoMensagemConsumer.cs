using ProcessadorContratacao.Application.DTOs;

namespace ProcessadorContratacao.Application.Ports;

// Port primário (driving) — abstrai o mecanismo de transporte de mensagens
public interface IContratacaoMensagemConsumer : IDisposable
{
    ContratacaoMensagemDto? Consumir(CancellationToken cancellationToken);
    void Confirmar();
}
