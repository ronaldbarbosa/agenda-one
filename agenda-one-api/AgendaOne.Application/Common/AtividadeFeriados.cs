using AgendaOne.Application.Abstractions.Services;
using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Domain.Entities;

namespace AgendaOne.Application.Common;

public static class AtividadeFeriados
{
    public static async Task<(
        IReadOnlyList<IntervaloOcorrencia> Ativas,
        IReadOnlyList<IntervaloOcorrencia> Ignoradas)> SepararAsync(
        IConsultaFeriados consultaFeriados,
        bool permiteFeriados,
        IEnumerable<IntervaloOcorrencia> intervalos,
        CancellationToken cancellationToken)
    {
        var ativas = new List<IntervaloOcorrencia>();
        var ignoradas = new List<IntervaloOcorrencia>();

        foreach (var intervalo in intervalos)
        {
            var feriado = permiteFeriados
                ? null
                : await EncontrarFeriadoAsync(consultaFeriados, intervalo, cancellationToken);
            if (feriado is null)
            {
                ativas.Add(intervalo);
            }
            else
            {
                ignoradas.Add(intervalo);
            }
        }

        return (ativas, ignoradas);
    }

    public static async Task RegistrarIgnoradasAsync(
        IAtividadeOcorrenciaRepository ocorrenciaRepository,
        Guid atividadeId,
        IEnumerable<IntervaloOcorrencia> ignoradas,
        CancellationToken cancellationToken)
    {
        foreach (var intervalo in ignoradas)
        {
            var ocorrencia = await ocorrenciaRepository.ObterAsync(
                atividadeId,
                intervalo.Inicio,
                cancellationToken);
            if (ocorrencia is null)
            {
                ocorrencia = new AtividadeOcorrencia(atividadeId, intervalo.Inicio);
                ocorrenciaRepository.Adicionar(ocorrencia);
            }

            ocorrencia.Remover();
        }
    }

    public static async Task ValidarAsync(
        IConsultaFeriados consultaFeriados,
        bool permiteFeriados,
        IEnumerable<IntervaloOcorrencia> intervalos,
        CancellationToken cancellationToken)
    {
        if (permiteFeriados)
        {
            return;
        }

        foreach (var intervalo in intervalos)
        {
            var feriado = await EncontrarFeriadoAsync(consultaFeriados, intervalo, cancellationToken);
            if (feriado.HasValue)
            {
                throw new InvalidOperationException(
                    $"Não é permitido cadastrar atividades em feriados nacionais ({feriado:dd/MM/yyyy}).");
            }
        }
    }

    private static async Task<DateOnly?> EncontrarFeriadoAsync(
        IConsultaFeriados consultaFeriados,
        IntervaloOcorrencia intervalo,
        CancellationToken cancellationToken)
    {
        var dia = DateOnly.FromDateTime(intervalo.Inicio);
        var ultimoDia = DateOnly.FromDateTime(intervalo.Fim.AddTicks(-1));
        while (dia <= ultimoDia)
        {
            if (await consultaFeriados.EhFeriadoNacionalAsync(dia, cancellationToken))
            {
                return dia;
            }

            dia = dia.AddDays(1);
        }

        return null;
    }
}
