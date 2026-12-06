using AgendaOne.Application.DTOs;
using AgendaOne.Domain.Entities;
using AgendaOne.Domain.Enums;

namespace AgendaOne.Application.Common;

public readonly record struct IntervaloOcorrencia(DateTime Inicio, DateTime Fim);

public static class AtividadeOcorrencias
{
    public static IReadOnlyList<IntervaloOcorrencia> GerarIntervalos(
        Atividade atividade,
        RecorrenciaAtividade? recorrencia)
    {
        if (recorrencia is null || !recorrencia.Ativo)
        {
            return new[] { new IntervaloOcorrencia(atividade.DataInicio, atividade.DataFim) };
        }

        return GerarIntervalos(atividade, recorrencia.TipoRecorrencia, recorrencia.DataFim);
    }

    public static IReadOnlyList<IntervaloOcorrencia> GerarIntervalos(
        Atividade atividade,
        TipoRecorrencia tipoRecorrencia,
        DateTime dataFim)
    {
        var intervalos = new List<IntervaloOcorrencia>
        {
            new(atividade.DataInicio, atividade.DataFim)
        };

        var duracao = atividade.DataFim - atividade.DataInicio;
        var proximoInicio = Avancar(atividade.DataInicio, tipoRecorrencia);

        while (proximoInicio <= dataFim)
        {
            intervalos.Add(new IntervaloOcorrencia(proximoInicio, proximoInicio + duracao));

            var anterior = proximoInicio;
            proximoInicio = Avancar(proximoInicio, tipoRecorrencia);

            if (proximoInicio <= anterior)
            {
                break;
            }
        }

        return intervalos;
    }

    public static IReadOnlyList<OcorrenciaDto> GerarDtoNoPeriodo(
        Atividade atividade,
        RecorrenciaAtividade recorrencia,
        DateTime periodoInicio,
        DateTime periodoFim,
        IReadOnlyCollection<AtividadeOcorrencia>? excecoes = null)
    {
        if (!recorrencia.Ativo)
        {
            return Array.Empty<OcorrenciaDto>();
        }

        return GerarIntervalos(atividade, recorrencia)
            .Select(intervalo => (Original: intervalo.Inicio, Intervalo: AplicarExcecao(intervalo, excecoes)))
            .Where(item => item.Intervalo.HasValue &&
                item.Intervalo.Value.Inicio >= periodoInicio &&
                item.Intervalo.Value.Inicio <= periodoFim)
            .Select(item =>
            {
                var excecao = excecoes?.FirstOrDefault(registro =>
                    registro.DataInicioOriginal == item.Original);
                var intervalo = item.Intervalo!.Value;
                return new OcorrenciaDto(
                    item.Original,
                    intervalo.Inicio,
                    intervalo.Fim,
                    excecao?.Titulo ?? atividade.Titulo,
                    excecao is null ? atividade.Descricao : excecao.Descricao,
                    excecao?.PermiteConflito ?? atividade.PermiteConflito,
                    excecao?.AntecedenciaNotificacaoMinutos ?? atividade.AntecedenciaNotificacaoMinutos);
            })
            .ToList();
    }

    public static bool PossuiOcorrenciaNoPeriodo(
        Atividade atividade,
        RecorrenciaAtividade? recorrencia,
        DateTime periodoInicio,
        DateTime periodoFim,
        IReadOnlyCollection<AtividadeOcorrencia>? excecoes = null)
        => GerarIntervalos(atividade, recorrencia)
            .Select(intervalo => AplicarExcecao(intervalo, excecoes))
            .Any(intervalo => intervalo.HasValue &&
                intervalo.Value.Inicio >= periodoInicio &&
                intervalo.Value.Inicio <= periodoFim);

    public static IReadOnlyList<IntervaloOcorrencia> GerarIntervalosComExcecoes(
        Atividade atividade,
        RecorrenciaAtividade? recorrencia,
        IReadOnlyCollection<AtividadeOcorrencia>? excecoes)
        => GerarIntervalos(atividade, recorrencia)
            .Select(intervalo => AplicarExcecao(intervalo, excecoes))
            .Where(intervalo => intervalo.HasValue)
            .Select(intervalo => intervalo!.Value)
            .ToList();

    public static IReadOnlyList<(DateTime Original, DateTime Inicio)> GerarOcorrenciasNoPeriodo(
        Atividade atividade,
        RecorrenciaAtividade? recorrencia,
        IReadOnlyCollection<AtividadeOcorrencia>? excecoes,
        DateTime periodoInicio,
        DateTime periodoFim)
    {
        var ocorrencias = new List<(DateTime Original, DateTime Inicio)>();
        var originaisGerados = new HashSet<DateTime>();
        var recorrente = recorrencia is { Ativo: true };
        var ultima = recorrente ? recorrencia!.DataFim : atividade.DataInicio;
        var inicio = atividade.DataInicio;

        if (recorrente)
        {
            var passoDias = recorrencia!.TipoRecorrencia switch
            {
                TipoRecorrencia.Diaria => 1,
                TipoRecorrencia.Semanal => 7,
                TipoRecorrencia.Quinzenal => 14,
                _ => 0
            };

            if (passoDias > 0 && periodoInicio > inicio)
            {
                var dias = Math.Floor((periodoInicio - inicio).TotalDays / passoDias) * passoDias;
                if (dias > 0)
                {
                    inicio = inicio.AddDays(dias);
                }
            }
        }

        for (var n = 0; inicio <= ultima && n < 100_000; n++)
        {
            originaisGerados.Add(inicio);
            var excecao = excecoes?.FirstOrDefault(registro =>
                registro.DataInicioOriginal == inicio);

            if (excecao?.Removida != true)
            {
                var efetivo = excecao?.DataInicio ?? inicio;
                if (efetivo >= periodoInicio && efetivo <= periodoFim)
                {
                    ocorrencias.Add((inicio, efetivo));
                }
            }

            if (!recorrente)
            {
                break;
            }

            var anterior = inicio;
            inicio = Avancar(inicio, recorrencia!.TipoRecorrencia);
            if (inicio <= anterior)
            {
                break;
            }
        }

        if (excecoes is not null)
        {
            foreach (var excecao in excecoes.Where(registro =>
                         registro.DataInicio.HasValue &&
                         !registro.Removida &&
                         !originaisGerados.Contains(registro.DataInicioOriginal)))
            {
                var dataInicio = excecao.DataInicio!.Value;
                if (dataInicio >= periodoInicio && dataInicio <= periodoFim)
                {
                    ocorrencias.Add((excecao.DataInicioOriginal, dataInicio));
                }
            }
        }

        return ocorrencias;
    }

    public static bool Sobrepoe(IntervaloOcorrencia primeiro, IntervaloOcorrencia segundo)
        => primeiro.Inicio < segundo.Fim && segundo.Inicio < primeiro.Fim;

    private static IntervaloOcorrencia? AplicarExcecao(
        IntervaloOcorrencia intervalo,
        IReadOnlyCollection<AtividadeOcorrencia>? excecoes)
    {
        var excecao = excecoes?.FirstOrDefault(registro =>
            registro.DataInicioOriginal == intervalo.Inicio);

        if (excecao?.Removida == true)
        {
            return null;
        }

        return new IntervaloOcorrencia(
            excecao?.DataInicio ?? intervalo.Inicio,
            excecao?.DataFim ?? intervalo.Fim);
    }

    public static bool HaConflito(
        IReadOnlyList<IntervaloOcorrencia> candidatos,
        IReadOnlyList<Atividade> outrasAtividades,
        IReadOnlyDictionary<Guid, RecorrenciaAtividade> recorrencias,
        IReadOnlyDictionary<Guid, IReadOnlyCollection<AtividadeOcorrencia>> excecoes)
    {
        foreach (var outra in outrasAtividades)
        {
            if (outra.PermiteConflito)
            {
                continue;
            }

            recorrencias.TryGetValue(outra.Id, out var recorrencia);
            var intervalos = GerarIntervalosComExcecoes(
                outra,
                recorrencia,
                excecoes.GetValueOrDefault(outra.Id));

            if (candidatos.Any(candidato =>
                    intervalos.Any(intervalo => Sobrepoe(candidato, intervalo))))
            {
                return true;
            }
        }

        return false;
    }

    private static DateTime Avancar(DateTime data, TipoRecorrencia tipoRecorrencia) =>
        tipoRecorrencia switch
        {
            TipoRecorrencia.Diaria => data.AddDays(1),
            TipoRecorrencia.Semanal => data.AddDays(7),
            TipoRecorrencia.Quinzenal => data.AddDays(14),
            TipoRecorrencia.Mensal => data.AddMonths(1),
            _ => throw new ArgumentOutOfRangeException(
                nameof(tipoRecorrencia),
                "O tipo de recorrência é inválido.")
        };
}
