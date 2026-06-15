using ContratacaoService.Domain.Events;

namespace ContratacaoService.Domain.Ports;

public interface IEventoContratacaoPublisher
{
    Task PublicarAsync(ContratacaoEfetivadaEvento evento);
}
