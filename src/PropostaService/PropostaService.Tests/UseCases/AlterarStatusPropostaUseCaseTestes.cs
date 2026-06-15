using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PropostaService.Application.DTOs;
using PropostaService.Application.UseCases;
using PropostaService.Domain.Common;
using PropostaService.Domain.Entities;
using PropostaService.Domain.Enums;
using PropostaService.Domain.Ports;

namespace PropostaService.Tests.UseCases;

public class AlterarStatusPropostaUseCaseTestes
{
    private readonly Mock<IPropostaRepository> _repositoryMock = new();
    private readonly AlterarStatusPropostaUseCase _useCase;

    public AlterarStatusPropostaUseCaseTestes()
    {
        _useCase = new AlterarStatusPropostaUseCase(
            _repositoryMock.Object,
            NullLogger<AlterarStatusPropostaUseCase>.Instance);
    }

    [Fact]
    public async Task Executar_DeveAtualizarStatusValidoComSucesso()
    {
        var proposta = new Proposta("Carlos Lima", "Vida", 3000m);
        _repositoryMock.Setup(r => r.ObterPorIdAsync(proposta.Id)).ReturnsAsync(proposta);
        _repositoryMock.Setup(r => r.AtualizarAsync(It.IsAny<Proposta>())).Returns(Task.CompletedTask);

        var resultado = await _useCase.ExecutarAsync(new AlterarStatusCommand(proposta.Id, StatusProposta.Aprovada));

        Assert.True(resultado.Sucesso);
        Assert.Equal("Aprovada", resultado.Valor!.Status);
    }

    [Fact]
    public async Task Executar_DeveRetornarFalha404SePropostaNaoEncontrada()
    {
        var id = Guid.NewGuid();
        _repositoryMock.Setup(r => r.ObterPorIdAsync(id)).ReturnsAsync((Proposta?)null);

        var resultado = await _useCase.ExecutarAsync(new AlterarStatusCommand(id, StatusProposta.Aprovada));

        Assert.False(resultado.Sucesso);
        Assert.Equal(TipoErro.NaoEncontrado, resultado.TipoDoErro);
    }

    [Fact]
    public async Task Executar_DeveRetornarFalha422SeTransicaoInvalida()
    {
        var proposta = new Proposta("Carlos Lima", "Vida", 3000m);
        proposta.AlterarStatus(StatusProposta.Aprovada);
        _repositoryMock.Setup(r => r.ObterPorIdAsync(proposta.Id)).ReturnsAsync(proposta);

        var resultado = await _useCase.ExecutarAsync(new AlterarStatusCommand(proposta.Id, StatusProposta.Rejeitada));

        Assert.False(resultado.Sucesso);
        Assert.Equal(TipoErro.RegraDeNegocio, resultado.TipoDoErro);
        _repositoryMock.Verify(r => r.AtualizarAsync(It.IsAny<Proposta>()), Times.Never);
    }
}
