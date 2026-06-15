using PropostaService.Domain.Enums;

namespace PropostaService.Application.DTOs;

public record AlterarStatusCommand(Guid Id, StatusProposta NovoStatus);
