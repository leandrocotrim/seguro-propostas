namespace ContratacaoService.Domain.Ports;

public record PropostaExternaDto(Guid Id, string Status);

public interface IPropostaServiceClient
{
    Task<PropostaExternaDto?> ObterPropostaPorIdAsync(Guid propostaId);
}
