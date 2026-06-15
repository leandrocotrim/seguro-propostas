using ContratacaoService.Application.DTOs;
using ContratacaoService.Application.UseCases;
using ContratacaoService.Domain.Common;
using ContratacaoService.Domain.Entities;
using ContratacaoService.Domain.Events;
using ContratacaoService.Domain.Ports;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace ContratacaoService.Tests.UseCases;

public class ContratarPropostaUseCaseTestes
{
    private readonly Mock<IContratacaoRepository> _contratacaoRepoMock = new();
    private readonly Mock<IPropostaServiceClient> _propostaClientMock = new();
    private readonly Mock<IEventoContratacaoPublisher> _publisherMock = new();
    private readonly ContratarPropostaUseCase _useCase;

    public ContratarPropostaUseCaseTestes()
    {
        _publisherMock
            .Setup(p => p.PublicarAsync(It.IsAny<ContratacaoEfetivadaEvento>()))
            .Returns(Task.CompletedTask);

        _useCase = new ContratarPropostaUseCase(
            _contratacaoRepoMock.Object,
            _propostaClientMock.Object,
            _publisherMock.Object,
            NullLogger<ContratarPropostaUseCase>.Instance);
    }

    [Fact]
    public async Task Executar_DeveCriarContratacaoQuandoPropostaAprovada()
    {
        var propostaId = Guid.NewGuid();
        _propostaClientMock.Setup(c => c.ObterPropostaPorIdAsync(propostaId))
            .ReturnsAsync(new PropostaExternaDto(propostaId, "Aprovada"));
        _contratacaoRepoMock.Setup(r => r.ObterPorPropostaIdAsync(propostaId))
            .ReturnsAsync((Contratacao?)null);
        _contratacaoRepoMock.Setup(r => r.AdicionarAsync(It.IsAny<Contratacao>()))
            .Returns(Task.CompletedTask);

        var resultado = await _useCase.ExecutarAsync(new ContratarPropostaCommand(propostaId));

        Assert.True(resultado.Sucesso);
        Assert.Equal(propostaId, resultado.Valor!.PropostaId);
        _contratacaoRepoMock.Verify(r => r.AdicionarAsync(It.IsAny<Contratacao>()), Times.Once);
        _publisherMock.Verify(p => p.PublicarAsync(It.IsAny<ContratacaoEfetivadaEvento>()), Times.Once);
    }

    [Fact]
    public async Task Executar_DeveFalharQuandoStatusEmAnalise()
    {
        var propostaId = Guid.NewGuid();
        _propostaClientMock.Setup(c => c.ObterPropostaPorIdAsync(propostaId))
            .ReturnsAsync(new PropostaExternaDto(propostaId, "EmAnalise"));

        var resultado = await _useCase.ExecutarAsync(new ContratarPropostaCommand(propostaId));

        Assert.False(resultado.Sucesso);
        Assert.Equal(TipoErro.RegraDeNegocio, resultado.TipoDoErro);
        Assert.Contains("EmAnalise", resultado.Erro);
        _publisherMock.Verify(p => p.PublicarAsync(It.IsAny<ContratacaoEfetivadaEvento>()), Times.Never);
    }

    [Fact]
    public async Task Executar_DeveFalharQuandoStatusRejeitada()
    {
        var propostaId = Guid.NewGuid();
        _propostaClientMock.Setup(c => c.ObterPropostaPorIdAsync(propostaId))
            .ReturnsAsync(new PropostaExternaDto(propostaId, "Rejeitada"));

        var resultado = await _useCase.ExecutarAsync(new ContratarPropostaCommand(propostaId));

        Assert.False(resultado.Sucesso);
        Assert.Equal(TipoErro.RegraDeNegocio, resultado.TipoDoErro);
        _publisherMock.Verify(p => p.PublicarAsync(It.IsAny<ContratacaoEfetivadaEvento>()), Times.Never);
    }

    [Fact]
    public async Task Executar_DeveFalharQuandoPropostaNaoEncontrada()
    {
        var propostaId = Guid.NewGuid();
        _propostaClientMock.Setup(c => c.ObterPropostaPorIdAsync(propostaId))
            .ReturnsAsync((PropostaExternaDto?)null);

        var resultado = await _useCase.ExecutarAsync(new ContratarPropostaCommand(propostaId));

        Assert.False(resultado.Sucesso);
        Assert.Equal(TipoErro.NaoEncontrado, resultado.TipoDoErro);
    }

    [Fact]
    public async Task Executar_DeveFalharQuandoPropostaJaFoiContratada()
    {
        var propostaId = Guid.NewGuid();
        _propostaClientMock.Setup(c => c.ObterPropostaPorIdAsync(propostaId))
            .ReturnsAsync(new PropostaExternaDto(propostaId, "Aprovada"));
        _contratacaoRepoMock.Setup(r => r.ObterPorPropostaIdAsync(propostaId))
            .ReturnsAsync(new Contratacao(propostaId));

        var resultado = await _useCase.ExecutarAsync(new ContratarPropostaCommand(propostaId));

        Assert.False(resultado.Sucesso);
        Assert.Equal(TipoErro.RegraDeNegocio, resultado.TipoDoErro);
        _contratacaoRepoMock.Verify(r => r.AdicionarAsync(It.IsAny<Contratacao>()), Times.Never);
        _publisherMock.Verify(p => p.PublicarAsync(It.IsAny<ContratacaoEfetivadaEvento>()), Times.Never);
    }

    [Fact]
    public async Task Executar_DeveFalharQuandoPropostaServiceIndisponivel()
    {
        var propostaId = Guid.NewGuid();
        _propostaClientMock.Setup(c => c.ObterPropostaPorIdAsync(propostaId))
            .ThrowsAsync(new HttpRequestException("Serviço indisponível"));

        var resultado = await _useCase.ExecutarAsync(new ContratarPropostaCommand(propostaId));

        Assert.False(resultado.Sucesso);
        Assert.Equal(TipoErro.ServicoIndisponivel, resultado.TipoDoErro);
        _publisherMock.Verify(p => p.PublicarAsync(It.IsAny<ContratacaoEfetivadaEvento>()), Times.Never);
    }
}
