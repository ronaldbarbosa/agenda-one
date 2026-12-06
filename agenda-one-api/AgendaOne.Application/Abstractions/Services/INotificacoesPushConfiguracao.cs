namespace AgendaOne.Application.Abstractions.Services;

public interface INotificacoesPushConfiguracao
{
    bool Habilitado { get; }

    string? ChavePublica { get; }

    int IntervaloSegundos { get; }
}
