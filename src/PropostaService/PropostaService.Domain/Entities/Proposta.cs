using PropostaService.Domain.Common;
using PropostaService.Domain.Enums;

namespace PropostaService.Domain.Entities;

public class Proposta
{
    public Guid Id { get; private set; }
    public string NomeSegurado { get; private set; } = string.Empty;
    public string TipoSeguro { get; private set; } = string.Empty;
    public decimal ValorProposto { get; private set; }
    public StatusProposta Status { get; private set; }
    public DateTime DataCriacao { get; private set; }

    private Proposta() { }

    public Proposta(string nomeSegurado, string tipoSeguro, decimal valorProposto)
    {
        if (string.IsNullOrWhiteSpace(nomeSegurado))
        {
            throw new ArgumentException("Nome do segurado é obrigatório.", nameof(nomeSegurado));
        }

        if (string.IsNullOrWhiteSpace(tipoSeguro))
        {
            throw new ArgumentException("Tipo de seguro é obrigatório.", nameof(tipoSeguro));
        }

        if (valorProposto <= 0)
        {
            throw new ArgumentException("Valor proposto deve ser maior que zero.", nameof(valorProposto));
        }

        Id = Guid.NewGuid();
        NomeSegurado = nomeSegurado;
        TipoSeguro = tipoSeguro;
        ValorProposto = valorProposto;
        Status = StatusProposta.EmAnalise;
        DataCriacao = DateTime.UtcNow;
    }

    public Result AlterarStatus(StatusProposta novoStatus)
    {
        if (Status != StatusProposta.EmAnalise)
        {
            return Result.Falha($"Transição de status inválida: {Status} → {novoStatus}");
        }

        if (novoStatus == StatusProposta.EmAnalise)
        {
            return Result.Falha("Transição de status inválida: proposta já está Em Análise.");
        }

        Status = novoStatus;
        return Result.Ok();
    }
}
