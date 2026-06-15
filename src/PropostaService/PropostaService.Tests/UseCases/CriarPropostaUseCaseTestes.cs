using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PropostaService.Application.DTOs;
using PropostaService.Application.UseCases;
using PropostaService.Domain.Entities;
using PropostaService.Domain.Ports;

namespace PropostaService.Tests.UseCases;

public class CriarPropostaUseCaseTestes
{
    private readonly Mock<IPropostaRepository> _repositoryMock = new();
    private readonly CriarPropostaUseCase _useCase;

    public CriarPropostaUseCaseTestes()
    {
        _useCase = new CriarPropostaUseCase(
            _repositoryMock.Object,
            NullLogger<CriarPropostaUseCase>.Instance);
    }

    [Fact]
    public async Task Executar_DevePersistirERetornarPropostaDto()
    {
        var command = new CriarPropostaCommand("Maria Souza", "Auto", 2500m);
        _repositoryMock
            .Setup(r => r.AdicionarAsync(It.IsAny<Proposta>()))
            .Returns(Task.CompletedTask);

        var resultado = await _useCase.ExecutarAsync(command);

        Assert.True(resultado.Sucesso);
        Assert.Equal("Maria Souza", resultado.Valor!.NomeSegurado);
        Assert.Equal("EmAnalise", resultado.Valor.Status);
        _repositoryMock.Verify(r => r.AdicionarAsync(It.IsAny<Proposta>()), Times.Once);
    }

    [Fact]
    public async Task Executar_DeveFalharSeNomeVazio()
    {
        var command = new CriarPropostaCommand("", "Auto", 2500m);
        var resultado = await _useCase.ExecutarAsync(command);
        Assert.False(resultado.Sucesso);
        Assert.NotNull(resultado.Erro);
    }

    [Fact]
    public async Task Executar_DeveFalharSeValorZero()
    {
        var command = new CriarPropostaCommand("Maria Souza", "Auto", 0m);
        var resultado = await _useCase.ExecutarAsync(command);
        Assert.False(resultado.Sucesso);
    }
}
