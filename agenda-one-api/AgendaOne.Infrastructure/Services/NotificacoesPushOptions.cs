namespace AgendaOne.Infrastructure.Services;

public sealed class NotificacoesPushOptions
{
    public const string Secao = "NotificacoesPush";
    public string ChavePublica { get; set; } = string.Empty;
    public string ChavePrivada { get; set; } = string.Empty;
    public string Assunto { get; set; } = "mailto:admin@agenda-one.local";
    public int IntervaloSegundos { get; set; } = 15;
    public bool Habilitado => !string.IsNullOrWhiteSpace(ChavePublica) && !string.IsNullOrWhiteSpace(ChavePrivada);
}
