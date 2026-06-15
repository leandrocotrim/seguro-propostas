namespace ProcessadorContratacao.Domain.Ports;

public interface INotificacaoSeguradoService
{
    Task NotificarAsync(Guid propostaId, DateTime dataContratacao);
}
