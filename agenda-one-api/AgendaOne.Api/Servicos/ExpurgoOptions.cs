namespace AgendaOne.Api.Servicos;

public sealed class ExpurgoOptions
{
    public const string Secao = "Expurgo";

    public int RetencaoDias { get; set; } = 90;
    public int IntervaloHoras { get; set; } = 24;
    public int TamanhoLote { get; set; } = 500;
    public bool ExecutarAoIniciar { get; set; }
}
