using Microsoft.Extensions.Logging;
using ProcessadorContratacao.Domain.Ports;

namespace ProcessadorContratacao.Infrastructure.Fakes;

// Adapter fake do port IApoliceService — demonstra o ponto de extensão
public class ApoliceServiceFake(ILogger<ApoliceServiceFake> logger) : IApoliceService
{
    public Task EmitirAsync(Guid contratacaoId, Guid propostaId)
    {
        logger.LogInformation(
            "[FAKE] Emitindo apólice para contratação {ContratacaoId}, proposta {PropostaId}",
            contratacaoId, propostaId);

        // TODO: Integrar com API da seguradora para emissão formal da apólice
        // TODO: Gerar PDF da apólice e armazenar em blob storage (ex: S3, Azure Blob)
        // TODO: Retornar e persistir número da apólice gerado

        return Task.CompletedTask;
    }
}
