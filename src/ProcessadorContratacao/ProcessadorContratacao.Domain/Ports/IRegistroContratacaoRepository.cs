using ProcessadorContratacao.Domain.Entities;

namespace ProcessadorContratacao.Domain.Ports;

public interface IRegistroContratacaoRepository
{
    Task AdicionarAsync(RegistroContratacao registro);
    Task<bool> ExisteAsync(Guid contratacaoId);
}
