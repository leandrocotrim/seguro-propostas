namespace ContratacaoService.Domain.Events;

public record ContratacaoEfetivadaEvento(Guid Id, Guid PropostaId, DateTime DataContratacao);
