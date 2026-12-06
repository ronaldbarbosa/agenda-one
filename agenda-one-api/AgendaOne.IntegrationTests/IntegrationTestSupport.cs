using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace AgendaOne.IntegrationTests;

internal sealed record UsuarioAutenticado(string Email, string Token, Guid Id);

internal static class IntegrationTestSupport
{
    internal const string Senha = "SenhaForte1!";

    internal static async Task<UsuarioAutenticado> CriarUsuarioAutenticadoAsync(
        HttpClient client,
        string nome = "Usuário Teste")
    {
        var email = $"usuario-{Guid.NewGuid():N}@teste.com";
        var criacao = await client.PostAsJsonAsync(
            "/usuarios",
            new { nome, email, senha = Senha });

        Assert.Equal(HttpStatusCode.OK, criacao.StatusCode);

        var login = await client.PostAsJsonAsync(
            "/autenticacao/login",
            new { email, senha = Senha });

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var corpo = await LerJsonAsync(login);
        return new UsuarioAutenticado(
            email,
            corpo.GetProperty("token").GetString()!,
            corpo.GetProperty("usuario").GetProperty("id").GetGuid());
    }

    internal static async Task<JsonElement> CriarAgendaAsync(
        HttpClient client,
        string token,
        string titulo = "Agenda",
        bool permiteFeriados = false,
        bool notificarCompartilhados = false)
    {
        var resposta = await EnviarAsync(
            client,
            HttpMethod.Post,
            "/agendas",
            token,
            new
            {
                titulo,
                descricao = (string?)null,
                permiteFeriados,
                duracaoMinimaAtividade = TimeSpan.FromMinutes(30),
                duracaoMaximaAtividade = TimeSpan.FromHours(2),
                notificarCompartilhados,
            });

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        return await LerJsonAsync(resposta);
    }

    internal static async Task<HttpResponseMessage> EnviarAsync(
        HttpClient client,
        HttpMethod metodo,
        string rota,
        string token,
        object? corpo = null)
    {
        using var requisicao = new HttpRequestMessage(metodo, rota);
        requisicao.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (corpo is not null) requisicao.Content = JsonContent.Create(corpo);

        return await client.SendAsync(requisicao);
    }

    internal static async Task<JsonElement> LerJsonAsync(HttpResponseMessage resposta)
    {
        var conteudo = await resposta.Content.ReadAsStringAsync();
        using var documento = JsonDocument.Parse(conteudo);
        return documento.RootElement.Clone();
    }
}
