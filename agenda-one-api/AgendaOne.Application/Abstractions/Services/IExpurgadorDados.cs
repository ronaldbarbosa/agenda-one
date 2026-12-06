namespace AgendaOne.Application.Abstractions.Services;

public sealed record ResultadoExpurgo(
    int Usuarios,
    int Credenciais,
    int Agendas,
    int Atividades,
    int Recorrencias,
    int Compartilhamentos);

public interface IExpurgadorDados
{
    Task<ResultadoExpurgo> ExpurgarAsync(
        DateTime limite,
        int tamanhoLote,
        CancellationToken cancellationToken = default);
}
