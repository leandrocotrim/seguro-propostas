namespace ContratacaoService.Domain.Common;

public class Result<T>
{
    public bool Sucesso { get; }
    public T? Valor { get; }
    public string? Erro { get; }
    public TipoErro? TipoDoErro { get; }

    private Result(bool sucesso, T? valor, string? erro, TipoErro? tipoDoErro)
    {
        Sucesso = sucesso;
        Valor = valor;
        Erro = erro;
        TipoDoErro = tipoDoErro;
    }

    public static Result<T> Ok(T valor) => new(true, valor, null, null);
    public static Result<T> Falha(string erro, TipoErro tipo = TipoErro.RegraDeNegocio) => new(false, default, erro, tipo);
}

public enum TipoErro
{
    NaoEncontrado,
    RegraDeNegocio,
    ServicoIndisponivel
}
