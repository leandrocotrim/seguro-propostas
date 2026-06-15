using ContratacaoService.Application.DTOs;
using ContratacaoService.Application.UseCases;
using ContratacaoService.Domain.Common;
using Microsoft.AspNetCore.Mvc;

namespace ContratacaoService.Api.Controllers;

[ApiController]
[Route("contratacoes")]
public class ContratoesController(
    ContratarPropostaUseCase contratarUseCase,
    ObterContratacaoPorPropostaUseCase obterUseCase) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(ContratacaoDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> Contratar([FromBody] ContratarPropostaCommand command)
    {
        var resultado = await contratarUseCase.ExecutarAsync(command);

        if (resultado.Sucesso)
        {
            return CreatedAtAction(
                nameof(ObterPorPropostaId),
                new { propostaId = resultado.Valor!.PropostaId },
                resultado.Valor);
        }

        return MapErro(resultado);
    }

    [HttpGet("proposta/{propostaId:guid}")]
    [ProducesResponseType(typeof(ContratacaoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObterPorPropostaId(Guid propostaId)
    {
        var resultado = await obterUseCase.ExecutarAsync(propostaId);

        if (!resultado.Sucesso)
        {
            return NotFound(new { erro = resultado.Erro });
        }

        return Ok(resultado.Valor);
    }

    private IActionResult MapErro<T>(Result<T> resultado)
    {
        return resultado.TipoDoErro switch
        {
            TipoErro.NaoEncontrado => NotFound(new { erro = resultado.Erro }),
            TipoErro.ServicoIndisponivel => StatusCode(502, new { erro = resultado.Erro }),
            _ => UnprocessableEntity(new { erro = resultado.Erro })
        };
    }
}
