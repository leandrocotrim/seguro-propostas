using System.Net;
using System.Net.Http.Json;
using ContratacaoService.Domain.Ports;
using Microsoft.Extensions.Logging;

namespace ContratacaoService.Infrastructure.HttpClients;

public class PropostaServiceHttpClient(
    HttpClient httpClient,
    ILogger<PropostaServiceHttpClient> logger) : IPropostaServiceClient
{
    public async Task<PropostaExternaDto?> ObterPropostaPorIdAsync(Guid propostaId)
    {
        logger.LogInformation(
            "GET PropostaService/propostas/{PropostaId}", propostaId);

        var response = await httpClient.GetAsync($"/propostas/{propostaId}");

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            logger.LogInformation(
                "PropostaService retornou 404 | PropostaId: {PropostaId}", propostaId);
            return null;
        }

        response.EnsureSuccessStatusCode();

        var dto = await response.Content.ReadFromJsonAsync<PropostaExternaDto>();

        logger.LogInformation(
            "PropostaService retornou 200 | PropostaId: {PropostaId} | Status: {Status}",
            propostaId, dto?.Status);

        return dto;
    }
}
