using System.Text.Json;
using System.Net.Http.Headers;
using System.Diagnostics;
using AgendaOne.Application.Abstractions.Services;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AgendaOne.Infrastructure.Services;

public sealed class InvertextoFeriadosService(
    HttpClient httpClient,
    IMemoryCache cache,
    IOptions<InvertextoFeriadosOptions> options,
    ILogger<InvertextoFeriadosService> logger) : IConsultaFeriados
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromHours(12);

    public async Task<bool> EhFeriadoNacionalAsync(
        DateOnly data,
        CancellationToken cancellationToken)
    {
        var feriados = await ObterFeriadosDoAnoAsync(data.Year, cancellationToken);
        return feriados.ContainsKey(data);
    }

    public async Task<IReadOnlyList<FeriadoNacional>> ListarNacionaisAsync(
        DateOnly dataInicio,
        DateOnly dataFim,
        CancellationToken cancellationToken)
    {
        var feriados = new List<FeriadoNacional>();
        for (var data = dataInicio; data <= dataFim; data = data.AddDays(1))
        {
            var feriadosDoAno = await ObterFeriadosDoAnoAsync(data.Year, cancellationToken);
            if (feriadosDoAno.TryGetValue(data, out var nome))
            {
                feriados.Add(new FeriadoNacional(data, nome));
            }
        }

        return feriados;
    }

    private async Task<IReadOnlyDictionary<DateOnly, string>> ObterFeriadosDoAnoAsync(
        int ano,
        CancellationToken cancellationToken)
    {
        var cacheKey = $"feriados-nacionais:{ano}";
        if (cache.TryGetValue(cacheKey, out IReadOnlyDictionary<DateOnly, string>? feriadosEmCache)
            && feriadosEmCache is not null)
        {
            logger.LogDebug("Feriados nacionais do ano {Ano} carregados do cache.", ano);
            return feriadosEmCache;
        }

        if (string.IsNullOrWhiteSpace(options.Value.Token))
        {
            throw new InvalidOperationException("O token da API de feriados não está configurado.");
        }

        using var requisicao = new HttpRequestMessage(HttpMethod.Get, $"v1/holidays/{ano}");
        requisicao.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.Value.Token);
        var cronometro = Stopwatch.StartNew();
        HttpResponseMessage resposta;
        try
        {
            resposta = await httpClient.SendAsync(requisicao, cancellationToken);
        }
        catch (HttpRequestException excecao)
        {
            logger.LogWarning(excecao, "Falha de transporte ao consultar feriados nacionais para {Ano}.", ano);
            throw;
        }

        using (resposta)
        {
            if (!resposta.IsSuccessStatusCode)
            {
                logger.LogWarning(
                    "A consulta de feriados para {Ano} falhou com status HTTP {StatusCode} após {DuracaoMs} ms.",
                    ano,
                    resposta.StatusCode,
                    cronometro.ElapsedMilliseconds);
                throw new HttpRequestException(
                    "Não foi possível consultar os feriados nacionais.",
                    null,
                    resposta.StatusCode);
            }

            await using var stream = await resposta.Content.ReadAsStreamAsync(cancellationToken);
            JsonDocument documento;
            try
            {
                documento = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
            }
            catch (JsonException excecao)
            {
                logger.LogWarning(excecao, "A resposta de feriados para {Ano} não contém JSON válido.", ano);
                throw new InvalidDataException("A API de feriados retornou uma resposta inválida.", excecao);
            }

            using (documento)
            {
                if (documento.RootElement.ValueKind != JsonValueKind.Array)
                {
                    logger.LogWarning("A resposta de feriados para {Ano} não contém uma lista.", ano);
                    throw new InvalidDataException("A API de feriados retornou uma resposta em formato inválido.");
                }

                var feriados = new Dictionary<DateOnly, string>();
                foreach (var feriado in documento.RootElement.EnumerateArray())
                {
                    if (!feriado.TryGetProperty("date", out var propriedadeData)
                        || propriedadeData.ValueKind != JsonValueKind.String
                        || !DateOnly.TryParse(propriedadeData.GetString(), out var data))
                    {
                        logger.LogWarning("A resposta de feriados para {Ano} contém um item sem data válida.", ano);
                        throw new InvalidDataException("A API de feriados retornou um feriado sem data válida.");
                    }

                    var nome = feriado.TryGetProperty("name", out var propriedadeNome)
                        && propriedadeNome.ValueKind == JsonValueKind.String
                        ? propriedadeNome.GetString()
                        : null;
                    feriados[data] = string.IsNullOrWhiteSpace(nome) ? "Feriado nacional" : nome;
                }

                cache.Set(cacheKey, feriados, CacheDuration);
                logger.LogInformation(
                    "Consulta de feriados para {Ano} concluída: {QuantidadeFeriados} itens em {DuracaoMs} ms.",
                    ano,
                    feriados.Count,
                    cronometro.ElapsedMilliseconds);
                return feriados;
            }
        }
    }
}
