namespace AgendaOne.Application.Abstractions.Services;

public interface IConsultaFeriados
{
    Task<bool> EhFeriadoNacionalAsync(DateOnly data, CancellationToken cancellationToken);

    Task<IReadOnlyList<FeriadoNacional>> ListarNacionaisAsync(
        DateOnly dataInicio,
        DateOnly dataFim,
        CancellationToken cancellationToken);
}

public sealed record FeriadoNacional(DateOnly Data, string Nome);
