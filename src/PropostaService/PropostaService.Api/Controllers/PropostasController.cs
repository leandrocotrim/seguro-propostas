using Microsoft.AspNetCore.Mvc;
using PropostaService.Application.DTOs;
using PropostaService.Application.UseCases;
using PropostaService.Domain.Common;
using PropostaService.Domain.Enums;

namespace PropostaService.Api.Controllers;

[ApiController]
[Route("propostas")]
public class PropostasController(
    CriarPropostaUseCase criarUseCase,
    ListarPropostasUseCase listarUseCase,
    ObterPropostaPorIdUseCase obterUseCase,
    AlterarStatusPropostaUseCase alterarStatusUseCase) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(PropostaDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Criar([FromBody] CriarPropostaCommand command)
    {
        var resultado = await criarUseCase.ExecutarAsync(command);

        if (!resultado.Sucesso)
        {
            return BadRequest(new { erro = resultado.Erro });
        }

        return CreatedAtAction(nameof(ObterPorId), new { id = resultado.Valor!.Id }, resultado.Valor);
    }

    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<PropostaDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Listar()
    {
        var resultado = await listarUseCase.ExecutarAsync();
        return Ok(resultado.Valor!.ToList());
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(PropostaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObterPorId(Guid id)
    {
        var resultado = await obterUseCase.ExecutarAsync(id);

        if (!resultado.Sucesso)
        {
            return NotFound(new { erro = resultado.Erro });
        }

        return Ok(resultado.Valor);
    }

    [HttpPatch("{id:guid}/status")]
    [ProducesResponseType(typeof(PropostaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> AlterarStatus(Guid id, [FromBody] AlterarStatusRequest request)
    {
        if (!Enum.TryParse<StatusProposta>(request.Status, out var novoStatus))
        {
            return BadRequest(new { erro = $"Status inválido: '{request.Status}'. Valores aceitos: EmAnalise, Aprovada, Rejeitada." });
        }

        var comando = new AlterarStatusCommand(id, novoStatus);
        var resultado = await alterarStatusUseCase.ExecutarAsync(comando);

        return MapResult(resultado);
    }

    private IActionResult MapResult<T>(Result<T> resultado) where T : class
    {
        if (resultado.Sucesso)
        {
            return Ok(resultado.Valor);
        }

        return resultado.TipoDoErro switch
        {
            TipoErro.NaoEncontrado => NotFound(new { erro = resultado.Erro }),
            _ => UnprocessableEntity(new { erro = resultado.Erro })
        };
    }
}

public record AlterarStatusRequest(string Status);
