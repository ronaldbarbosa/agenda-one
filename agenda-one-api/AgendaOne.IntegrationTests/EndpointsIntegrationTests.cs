using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AgendaOne.Domain.Entities;
using AgendaOne.Infrastructure.Persistence;
using AgendaOne.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AgendaOne.IntegrationTests;

[Collection(ApiCollection.Name)]
[Trait("RNF", "RNF02")]
[Trait("RNF", "RNF03")]
[Trait("RegraNegocio", "RN-USU-05")]
public sealed class EndpointsIntegrationTests(AgendaOneApiFixture fixture)
{
    private const string Senha = "SenhaForte1!";

    [Fact]
    public async Task Deve_retornar_erro_padronizado_quando_nao_autenticado()
    {
        var resposta = await fixture.Client.GetAsync("/usuarios/perfil");

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
        Assert.Equal("application/json", resposta.Content.Headers.ContentType?.MediaType);

        var corpo = await LerJsonAsync(resposta);

        Assert.Equal("Não autorizado", corpo.GetProperty("titulo").GetString());
        Assert.Equal(401, corpo.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(corpo.GetProperty("traceId").GetString()));
    }

    [Fact]
    public async Task Deve_retornar_erro_padronizado_quando_validacao_falha()
    {
        var resposta = await fixture.Client.PostAsJsonAsync(
            "/usuarios",
            new { nome = "", email = "invalido", senha = "" });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);

        var corpo = await LerJsonAsync(resposta);

        Assert.Equal("Requisição inválida", corpo.GetProperty("titulo").GetString());
        Assert.Equal(400, corpo.GetProperty("status").GetInt32());
        Assert.True(corpo.GetProperty("erros").TryGetProperty("Email", out _));
        Assert.False(string.IsNullOrWhiteSpace(corpo.GetProperty("traceId").GetString()));
    }

    [Fact]
    public async Task Deve_exigir_autenticacao_nas_rotas_protegidas()
    {
        var rotas = new[]
        {
            "/usuarios/perfil",
            "/agendas",
            $"/atividades?agendaId={Guid.NewGuid()}",
            $"/atividades/{Guid.NewGuid()}"
        };

        foreach (var rota in rotas)
        {
            var resposta = await fixture.Client.GetAsync(rota);

            Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
        }
    }

    [Fact]
    public async Task Deve_autenticar_e_acessar_rotas_protegidas()
    {
        var email = await CriarUsuarioAsync();
        var token = await AutenticarAsync(email);

        using var requisicaoPerfil = new HttpRequestMessage(HttpMethod.Get, "/usuarios/perfil");
        requisicaoPerfil.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var respostaPerfil = await fixture.Client.SendAsync(requisicaoPerfil);

        Assert.Equal(HttpStatusCode.OK, respostaPerfil.StatusCode);

        var perfil = await LerJsonAsync(respostaPerfil);
        Assert.Equal(email, perfil.GetProperty("email").GetString());

        using var requisicaoAgendas = new HttpRequestMessage(HttpMethod.Get, "/agendas");
        requisicaoAgendas.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var respostaAgendas = await fixture.Client.SendAsync(requisicaoAgendas);

        Assert.Equal(HttpStatusCode.OK, respostaAgendas.StatusCode);
    }

    [Fact]
    public async Task Deve_retornar_erro_padronizado_quando_recurso_nao_encontrado()
    {
        var email = await CriarUsuarioAsync();
        var token = await AutenticarAsync(email);

        using var requisicao = new HttpRequestMessage(
            HttpMethod.Get,
            $"/agendas/{Guid.NewGuid()}");
        requisicao.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var resposta = await fixture.Client.SendAsync(requisicao);

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);

        var corpo = await LerJsonAsync(resposta);

        Assert.Equal("Recurso não encontrado", corpo.GetProperty("titulo").GetString());
        Assert.Equal(404, corpo.GetProperty("status").GetInt32());
    }

    [Fact]
    [Trait("RegraNegocio", "RN-CON-03")]
    public async Task Deve_ignorar_atividade_excluida_na_consulta_para_conflito()
    {
        using var escopo = fixture.Factory.Services.CreateScope();
        var contexto = escopo.ServiceProvider.GetRequiredService<AppDbContext>();

        var usuario = new Usuario("Usuário Teste", $"{Guid.NewGuid():N}@teste.com");
        var agenda = new Agenda(
            usuario.Id,
            "Trabalho",
            null,
            false,
            TimeSpan.FromMinutes(30),
            TimeSpan.FromHours(2));
        var inicio = DateTime.UtcNow.AddDays(1);

        var ativa = new Atividade(
            agenda.Id,
            "Ativa",
            null,
            inicio,
            inicio.AddHours(1),
            false,
            null);

        var excluida = new Atividade(
            agenda.Id,
            "Excluída",
            null,
            inicio.AddHours(2),
            inicio.AddHours(3),
            false,
            null);
        excluida.Excluir();

        contexto.Usuarios.Add(usuario);
        contexto.Agendas.Add(agenda);
        contexto.Atividades.AddRange(ativa, excluida);
        await contexto.SaveChangesAsync();

        var repositorio = new AtividadeRepository(contexto);

        var atividades = await repositorio.ListarParaConflitoAsync(agenda.Id);

        Assert.Contains(atividades, atividade => atividade.Id == ativa.Id);
        Assert.DoesNotContain(atividades, atividade => atividade.Id == excluida.Id);
    }


    [Fact]
    public async Task Deve_retornar_erro_padronizado_quando_acesso_negado()
    {
        var emailDono = await CriarUsuarioAsync();
        var tokenDono = await AutenticarAsync(emailDono);
        var agenda = await CriarAgendaAsync(tokenDono);

        var emailOutro = await CriarUsuarioAsync();
        var tokenOutro = await AutenticarAsync(emailOutro);

        using var requisicao = new HttpRequestMessage(
            HttpMethod.Put,
            $"/agendas/{agenda.GetProperty("id").GetGuid()}")
        {
            Content = JsonContent.Create(new
            {
                titulo = "Agenda alterada",
                descricao = (string?)null,
                permiteFeriados = false,
                duracaoMinimaAtividade = TimeSpan.FromMinutes(30),
                duracaoMaximaAtividade = TimeSpan.FromHours(2)
            })
        };
        requisicao.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokenOutro);

        var resposta = await fixture.Client.SendAsync(requisicao);

        Assert.Equal(HttpStatusCode.Forbidden, resposta.StatusCode);

        var corpo = await LerJsonAsync(resposta);

        Assert.Equal("Acesso negado", corpo.GetProperty("titulo").GetString());
        Assert.Equal(403, corpo.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(corpo.GetProperty("traceId").GetString()));
    }

    private async Task<string> CriarUsuarioAsync()
    {
        var email = $"usuario-{Guid.NewGuid():N}@teste.com";

        var resposta = await fixture.Client.PostAsJsonAsync(
            "/usuarios",
            new { nome = "Usuário Teste", email, senha = Senha });

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

        return email;
    }



    [Fact]
    public async Task Deve_retornar_erro_padronizado_quando_regra_de_negocio_violada()
    {
        var email = await CriarUsuarioAsync();
        var token = await AutenticarAsync(email);
        var agenda = await CriarAgendaAsync(token);
        var agendaId = agenda.GetProperty("id").GetGuid();

        using var desativacao = new HttpRequestMessage(
            HttpMethod.Patch,
            $"/agendas/{agendaId}/ativacao")
        {
            Content = JsonContent.Create(new { ativo = false })
        };
        desativacao.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var respostaDesativacao = await fixture.Client.SendAsync(desativacao);
        Assert.Equal(HttpStatusCode.OK, respostaDesativacao.StatusCode);

        using var atualizacao = new HttpRequestMessage(
            HttpMethod.Put,
            $"/agendas/{agendaId}")
        {
            Content = JsonContent.Create(new
            {
                titulo = "Agenda alterada",
                descricao = (string?)null,
                permiteFeriados = false,
                duracaoMinimaAtividade = TimeSpan.FromMinutes(30),
                duracaoMaximaAtividade = TimeSpan.FromHours(2)
            })
        };
        atualizacao.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var resposta = await fixture.Client.SendAsync(atualizacao);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, resposta.StatusCode);

        var corpo = await LerJsonAsync(resposta);

        Assert.Equal("Regra de negócio violada", corpo.GetProperty("titulo").GetString());
        Assert.Equal(422, corpo.GetProperty("status").GetInt32());
        Assert.Equal("Agenda inativa não permite edição.", corpo.GetProperty("detalhe").GetString());
    }

    private async Task<JsonElement> CriarAgendaAsync(string token)
    {
        using var requisicao = new HttpRequestMessage(HttpMethod.Post, "/agendas")
        {
            Content = JsonContent.Create(new
            {
                titulo = "Agenda",
                descricao = (string?)null,
                permiteFeriados = false,
                duracaoMinimaAtividade = TimeSpan.FromMinutes(30),
                duracaoMaximaAtividade = TimeSpan.FromHours(2)
            })
        };
        requisicao.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var resposta = await fixture.Client.SendAsync(requisicao);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

        return await LerJsonAsync(resposta);
    }

    private async Task<string> AutenticarAsync(string email)
    {
        var resposta = await fixture.Client.PostAsJsonAsync(
            "/autenticacao/login",
            new { email, senha = Senha });

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

        var corpo = await LerJsonAsync(resposta);

        return corpo.GetProperty("token").GetString()!;
    }

    private static async Task<JsonElement> LerJsonAsync(HttpResponseMessage resposta)
    {
        var conteudo = await resposta.Content.ReadAsStringAsync();

        using var documento = JsonDocument.Parse(conteudo);

        return documento.RootElement.Clone();
    }
}
