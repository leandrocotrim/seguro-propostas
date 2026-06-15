namespace ProcessadorContratacao.Domain.Ports;

public interface IApoliceService
{
    Task EmitirAsync(Guid contratacaoId, Guid propostaId);
}
