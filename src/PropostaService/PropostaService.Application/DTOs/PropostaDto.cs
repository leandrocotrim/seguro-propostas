namespace PropostaService.Application.DTOs;

public record PropostaDto(
    Guid Id,
    string NomeSegurado,
    string TipoSeguro,
    decimal ValorProposto,
    string Status,
    DateTime DataCriacao);
