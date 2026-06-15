namespace PropostaService.Domain.Common;

public enum TipoErro
{
    NaoEncontrado,
    RegraDeNegocio
}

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

public class Result
{
    public bool Sucesso { get; }
    public string? Erro { get; }

    private Result(bool sucesso, string? erro)
    {
        Sucesso = sucesso;
        Erro = erro;
    }

    public static Result Ok() => new(true, null);
    public static Result Falha(string erro) => new(false, erro);
}
