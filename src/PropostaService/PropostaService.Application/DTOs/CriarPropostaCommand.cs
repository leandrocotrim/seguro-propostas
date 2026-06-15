namespace PropostaService.Application.DTOs;

public record CriarPropostaCommand(
    string NomeSegurado,
    string TipoSeguro,
    decimal ValorProposto);
