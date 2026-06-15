using ContratacaoService.Domain.Entities;

namespace ContratacaoService.Tests.Domain;

public class ContratacaoTestes
{
    [Fact]
    public void Criar_DevePreencherIdEDataContratacao()
    {
        var propostaId = Guid.NewGuid();
        var contratacao = new Contratacao(propostaId);

        Assert.NotEqual(Guid.Empty, contratacao.Id);
        Assert.Equal(propostaId, contratacao.PropostaId);
        Assert.True(contratacao.DataContratacao <= DateTime.UtcNow);
    }

    [Fact]
    public void Criar_DeveLancarExcecaoSePropostaIdVazio()
    {
        Assert.Throws<ArgumentException>(() => new Contratacao(Guid.Empty));
    }
}
