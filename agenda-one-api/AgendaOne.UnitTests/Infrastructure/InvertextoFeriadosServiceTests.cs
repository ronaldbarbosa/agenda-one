using System.Net;
using System.Text;
using AgendaOne.Infrastructure.Services;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace AgendaOne.UnitTests.Infrastructure;

[Trait("RegraNegocio", "RN-FER-01")]
public sealed class InvertextoFeriadosServiceTests
{
    [Fact]
    public async Task Deve_consultar_api_autenticada_e_reutilizar_cache()
    {
        var handler = new HandlerFeriados(_ => RespostaJson(
            """
            [
              { "date": "2025-01-01", "name": "Confraternização Universal" },
              { "date": "2025-12-25", "name": "Natal" }
            ]
            """));
        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://api.invertexto.com/"),
        };
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var servico = CriarServico(httpClient, cache);

        Assert.True(await servico.EhFeriadoNacionalAsync(
            new DateOnly(2025, 1, 1),
            CancellationToken.None));
        Assert.False(await servico.EhFeriadoNacionalAsync(
            new DateOnly(2025, 1, 2),
            CancellationToken.None));

        var feriados = await servico.ListarNacionaisAsync(
            new DateOnly(2025, 12, 24),
            new DateOnly(2025, 12, 26),
            CancellationToken.None);

        var feriado = Assert.Single(feriados);
        Assert.Equal(new DateOnly(2025, 12, 25), feriado.Data);
        Assert.Equal("Natal", feriado.Nome);

        var requisicao = Assert.Single(handler.Requisicoes);
        Assert.Equal("https://api.invertexto.com/v1/holidays/2025", requisicao.Uri?.AbsoluteUri);
        Assert.Equal("Bearer token-teste", requisicao.Autorizacao);
    }

    [Fact]
    public async Task Deve_consultar_cada_ano_do_periodo()
    {
        var handler = new HandlerFeriados(requisicao =>
        {
            if (requisicao.RequestUri?.AbsolutePath.EndsWith("/2024") == true)
            {
                return RespostaJson("""[{ "date": "2024-12-31", "name": "Véspera de Ano Novo" }]""");
            }

            return RespostaJson("""[{ "date": "2025-01-01", "name": "Ano Novo" }]""");
        });
        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://api.invertexto.com/"),
        };
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var servico = CriarServico(httpClient, cache);

        var feriados = await servico.ListarNacionaisAsync(
            new DateOnly(2024, 12, 31),
            new DateOnly(2025, 1, 1),
            CancellationToken.None);

        Assert.Equal(2, feriados.Count);
        Assert.Equal(2, handler.Requisicoes.Count);
    }

    [Fact]
    public async Task Deve_rejeitar_consulta_sem_token()
    {
        var handler = new HandlerFeriados(_ => RespostaJson("[]"));
        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://api.invertexto.com/"),
        };
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var servico = CriarServico(httpClient, cache, token: "");

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            servico.EhFeriadoNacionalAsync(new DateOnly(2025, 1, 1), CancellationToken.None));
        Assert.Empty(handler.Requisicoes);
    }

    [Fact]
    public async Task Deve_rejeitar_status_de_erro_da_api()
    {
        var handler = new HandlerFeriados(_ =>
            new HttpResponseMessage(HttpStatusCode.Unauthorized));
        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://api.invertexto.com/"),
        };
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var servico = CriarServico(httpClient, cache);

        var excecao = await Assert.ThrowsAsync<HttpRequestException>(() =>
            servico.EhFeriadoNacionalAsync(new DateOnly(2025, 1, 1), CancellationToken.None));

        Assert.Equal(HttpStatusCode.Unauthorized, excecao.StatusCode);
    }

    [Fact]
    public async Task Deve_rejeitar_json_invalido()
    {
        var handler = new HandlerFeriados(_ => RespostaJson("não é json"));
        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://api.invertexto.com/"),
        };
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var servico = CriarServico(httpClient, cache);

        await Assert.ThrowsAsync<InvalidDataException>(() =>
            servico.EhFeriadoNacionalAsync(new DateOnly(2025, 1, 1), CancellationToken.None));
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""[{ "name": "Sem data" }]""")]
    public async Task Deve_rejeitar_formato_de_feriados_invalido(string json)
    {
        var handler = new HandlerFeriados(_ => RespostaJson(json));
        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://api.invertexto.com/"),
        };
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var servico = CriarServico(httpClient, cache);

        await Assert.ThrowsAsync<InvalidDataException>(() =>
            servico.EhFeriadoNacionalAsync(new DateOnly(2025, 1, 1), CancellationToken.None));
    }

    private static InvertextoFeriadosService CriarServico(
        HttpClient httpClient,
        IMemoryCache cache,
        string token = "token-teste")
        => new(
            httpClient,
            cache,
            Options.Create(new InvertextoFeriadosOptions { Token = token }),
            NullLogger<InvertextoFeriadosService>.Instance);

    private static HttpResponseMessage RespostaJson(string json)
        => new(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json"),
        };

    private sealed class HandlerFeriados(
        Func<HttpRequestMessage, HttpResponseMessage> responder) : HttpMessageHandler
    {
        public List<(Uri? Uri, string? Autorizacao)> Requisicoes { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Requisicoes.Add((request.RequestUri, request.Headers.Authorization?.ToString()));
            return Task.FromResult(responder(request));
        }
    }
}
