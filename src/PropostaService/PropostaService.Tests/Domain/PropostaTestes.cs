using PropostaService.Domain.Entities;
using PropostaService.Domain.Enums;

namespace PropostaService.Tests.Domain;

public class PropostaTestes
{
    [Fact]
    public void Criar_DeveIniciarComStatusEmAnalise()
    {
        var proposta = new Proposta("João Silva", "Vida", 1500m);
        Assert.Equal(StatusProposta.EmAnalise, proposta.Status);
    }

    [Fact]
    public void Criar_DevePreencherIdEDataCriacao()
    {
        var proposta = new Proposta("João Silva", "Vida", 1500m);
        Assert.NotEqual(Guid.Empty, proposta.Id);
        Assert.True(proposta.DataCriacao <= DateTime.UtcNow);
    }

    [Fact]
    public void AlterarStatus_DeveAprovarQuandoEmAnalise()
    {
        var proposta = new Proposta("João Silva", "Vida", 1500m);
        var resultado = proposta.AlterarStatus(StatusProposta.Aprovada);
        Assert.True(resultado.Sucesso);
        Assert.Equal(StatusProposta.Aprovada, proposta.Status);
    }

    [Fact]
    public void AlterarStatus_DeveRejeitarQuandoEmAnalise()
    {
        var proposta = new Proposta("João Silva", "Vida", 1500m);
        var resultado = proposta.AlterarStatus(StatusProposta.Rejeitada);
        Assert.True(resultado.Sucesso);
        Assert.Equal(StatusProposta.Rejeitada, proposta.Status);
    }

    [Fact]
    public void AlterarStatus_NaoDeveTransitarDeAprovadaParaRejeitada()
    {
        var proposta = new Proposta("João Silva", "Vida", 1500m);
        proposta.AlterarStatus(StatusProposta.Aprovada);

        var resultado = proposta.AlterarStatus(StatusProposta.Rejeitada);

        Assert.False(resultado.Sucesso);
        Assert.Equal(StatusProposta.Aprovada, proposta.Status);
    }

    [Fact]
    public void AlterarStatus_NaoDeveTransitarDeRejeitadaParaAprovada()
    {
        var proposta = new Proposta("João Silva", "Vida", 1500m);
        proposta.AlterarStatus(StatusProposta.Rejeitada);

        var resultado = proposta.AlterarStatus(StatusProposta.Aprovada);

        Assert.False(resultado.Sucesso);
        Assert.Equal(StatusProposta.Rejeitada, proposta.Status);
    }

    [Fact]
    public void AlterarStatus_NaoDevePermitirTransicaoParaEmAnalise()
    {
        var proposta = new Proposta("João Silva", "Vida", 1500m);
        var resultado = proposta.AlterarStatus(StatusProposta.EmAnalise);
        Assert.False(resultado.Sucesso);
    }

    [Fact]
    public void Criar_DeveLancarExcecaoSeNomeVazio()
    {
        Assert.Throws<ArgumentException>(() => new Proposta("", "Vida", 1500m));
    }

    [Fact]
    public void Criar_DeveLancarExcecaoSeValorNegativo()
    {
        Assert.Throws<ArgumentException>(() => new Proposta("João Silva", "Vida", -1m));
    }
}
