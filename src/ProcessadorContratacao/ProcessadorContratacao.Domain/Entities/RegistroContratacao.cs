namespace ProcessadorContratacao.Domain.Entities;

public class RegistroContratacao
{
    public Guid Id { get; private set; }
    public Guid ContratacaoId { get; private set; }
    public Guid PropostaId { get; private set; }
    public DateTime DataContratacao { get; private set; }
    public DateTime DataProcessamento { get; private set; }

    private RegistroContratacao() { }

    public RegistroContratacao(Guid contratacaoId, Guid propostaId, DateTime dataContratacao)
    {
        if (contratacaoId == Guid.Empty)
        {
            throw new ArgumentException("ContratacaoId é obrigatório.", nameof(contratacaoId));
        }

        if (propostaId == Guid.Empty)
        {
            throw new ArgumentException("PropostaId é obrigatório.", nameof(propostaId));
        }

        Id = Guid.NewGuid();
        ContratacaoId = contratacaoId;
        PropostaId = propostaId;
        DataContratacao = dataContratacao;
        DataProcessamento = DateTime.UtcNow;
    }
}
