using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AgendaOne.Application.Features.Notificacoes.Commands.ProcessarNotificacoesPush;
using AgendaOne.Domain.Entities;
using AgendaOne.Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AgendaOne.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class NotificacoesPushIntegrationTests(AgendaOneApiFixture fixture)
{
    private const string Senha = "SenhaForte1!";

    [Fact]
    [Trait("RF", "RF06")]
    public async Task Configuracao_deve_expor_chave_publica_e_exigir_autenticacao()
    {
        var semAutenticacao = await fixture.Client.GetAsync("/notificacoes/configuracao");
        Assert.Equal(HttpStatusCode.Unauthorized, semAutenticacao.StatusCode);

        var token = await CriarEAutenticarUsuarioAsync();
        using var requisicao = CriarRequisicao(HttpMethod.Get, "/notificacoes/configuracao", token);
        var resposta = await fixture.Client.SendAsync(requisicao);
        var corpo = await LerJsonAsync(resposta);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.True(corpo.GetProperty("habilitado").GetBoolean());
        Assert.Equal("chave-publica-teste", corpo.GetProperty("chavePublica").GetString());
    }

    [Fact]
    [Trait("RF", "RF06")]
    public async Task Assinatura_deve_ser_validada_associada_ao_usuario_e_revogavel_pelo_dono()
    {
        var tokenDono = await CriarEAutenticarUsuarioAsync();
        var tokenOutro = await CriarEAutenticarUsuarioAsync();
        var endpoint = $"https://fcm.googleapis.com/fcm/send/{Guid.NewGuid():N}";
        var assinatura = new
        {
            endpoint,
            chavePublica = "chave-publica-browser",
            chaveAutenticacao = "chave-autenticacao-browser"
        };

        using var registro = CriarRequisicao(HttpMethod.Post, "/notificacoes/assinaturas", tokenDono);
        registro.Content = JsonContent.Create(assinatura);
        var respostaRegistro = await fixture.Client.SendAsync(registro);

        Assert.Equal(HttpStatusCode.NoContent, respostaRegistro.StatusCode);
        using (var escopo = fixture.Factory.Services.CreateScope())
        {
            var contexto = escopo.ServiceProvider.GetRequiredService<AppDbContext>();
            var salvo = await contexto.AssinaturasPush.SingleAsync(x => x.Endpoint == endpoint);
            var requisicaoPerfil = CriarRequisicao(HttpMethod.Get, "/usuarios/perfil", tokenDono);
            using var respostaPerfil = await fixture.Client.SendAsync(requisicaoPerfil);
            var perfil = await LerJsonAsync(respostaPerfil);
            Assert.Equal(perfil.GetProperty("id").GetGuid(), salvo.UsuarioId);
            Assert.Equal("chave-publica-browser", salvo.ChavePublica);
        }

        using var remocaoOutro = CriarRequisicao(HttpMethod.Delete, "/notificacoes/assinaturas", tokenOutro);
        remocaoOutro.Content = JsonContent.Create(new { endpoint });
        var respostaRemocaoOutro = await fixture.Client.SendAsync(remocaoOutro);
        Assert.Equal(HttpStatusCode.NoContent, respostaRemocaoOutro.StatusCode);
        await AssertAssinaturaExisteAsync(endpoint);

        using var remocaoDono = CriarRequisicao(HttpMethod.Delete, "/notificacoes/assinaturas", tokenDono);
        remocaoDono.Content = JsonContent.Create(new { endpoint });
        var respostaRemocaoDono = await fixture.Client.SendAsync(remocaoDono);
        Assert.Equal(HttpStatusCode.NoContent, respostaRemocaoDono.StatusCode);
        await AssertAssinaturaNaoExisteAsync(endpoint);
    }

    [Fact]
    [Trait("RF", "RF06")]
    public async Task Agenda_deve_deixar_notificacoes_para_compartilhados_desativadas_por_padrao()
    {
        var token = await CriarEAutenticarUsuarioAsync();
        using var requisicao = CriarRequisicao(HttpMethod.Post, "/agendas", token);
        requisicao.Content = JsonContent.Create(new
        {
            titulo = "Agenda padrão push",
            descricao = (string?)null,
            permiteFeriados = false,
            duracaoMinimaAtividade = (TimeSpan?)null,
            duracaoMaximaAtividade = (TimeSpan?)null
        });

        var resposta = await fixture.Client.SendAsync(requisicao);
        var agenda = await LerJsonAsync(resposta);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.False(agenda.GetProperty("notificarCompartilhados").GetBoolean());
    }

    [Theory]
    [InlineData("http://fcm.googleapis.com/fcm/send/teste")]
    [InlineData("https://127.0.0.1/interno")]
    [InlineData("https://push.exemplo.com/subscricao")]
    [Trait("RF", "RF06")]
    public async Task Registro_deve_recusar_endpoints_que_nao_sao_de_servicos_push_conhecidos(string endpoint)
    {
        var token = await CriarEAutenticarUsuarioAsync();
        using var requisicao = CriarRequisicao(HttpMethod.Post, "/notificacoes/assinaturas", token);
        requisicao.Content = JsonContent.Create(new
        {
            endpoint,
            chavePublica = "chave-publica-browser",
            chaveAutenticacao = "chave-autenticacao-browser"
        });

        var resposta = await fixture.Client.SendAsync(requisicao);

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    [Trait("RF", "RF06")]
    public async Task Lembrete_deve_ir_ao_dono_e_aos_compartilhados_somente_quando_habilitado(
        bool notificarCompartilhados,
        bool esperadoCompartilhado)
    {
        var dono = new Usuario("Dono", $"dono-{Guid.NewGuid():N}@teste.com");
        var compartilhado = new Usuario("Compartilhado", $"compartilhado-{Guid.NewGuid():N}@teste.com");
        var agenda = new Agenda(
            dono.Id,
            "Agenda de teste push",
            null,
            false,
            null,
            null,
            notificarCompartilhados);
        var compartilhamento = new AgendaCompartilhamento(agenda.Id, compartilhado.Id);
        var inicio = DateTime.UtcNow.AddMinutes(2);
        var atividade = new Atividade(
            agenda.Id,
            "Atividade para lembrete",
            null,
            inicio,
            inicio.AddMinutes(30),
            false,
            5);
        var endpointDono = $"https://fcm.googleapis.com/fcm/send/{Guid.NewGuid():N}";
        var endpointCompartilhado = $"https://fcm.googleapis.com/fcm/send/{Guid.NewGuid():N}";

        using (var escopo = fixture.Factory.Services.CreateScope())
        {
            var contexto = escopo.ServiceProvider.GetRequiredService<AppDbContext>();
            contexto.Usuarios.AddRange(dono, compartilhado);
            contexto.Agendas.Add(agenda);
            contexto.AgendaCompartilhamentos.Add(compartilhamento);
            contexto.Atividades.Add(atividade);
            contexto.AssinaturasPush.AddRange(
                new AssinaturaPush(dono.Id, endpointDono, "p256dh-dono", "auth-dono"),
                new AssinaturaPush(compartilhado.Id, endpointCompartilhado, "p256dh-compartilhado", "auth-compartilhado"));
            await contexto.SaveChangesAsync();
        }

        var sender = fixture.Factory.Services.GetRequiredService<NotificacoesPushSenderFake>();
        using (var escopo = fixture.Factory.Services.CreateScope())
        {
            var mediator = escopo.ServiceProvider.GetRequiredService<ISender>();
            await mediator.Send(new ProcessarNotificacoesPushCommand());
        }

        var enviosAtividade = sender.Envios.Where(envio =>
            envio.Endpoint == endpointDono || envio.Endpoint == endpointCompartilhado).ToArray();
        Assert.Contains(enviosAtividade, envio => envio.Endpoint == endpointDono);
        Assert.Equal(esperadoCompartilhado,
            enviosAtividade.Any(envio => envio.Endpoint == endpointCompartilhado));
        Assert.Contains(enviosAtividade, envio => envio.Payload.Contains("Atividade para lembrete", StringComparison.Ordinal));

        using (var escopo = fixture.Factory.Services.CreateScope())
        {
            var mediator = escopo.ServiceProvider.GetRequiredService<ISender>();
            await mediator.Send(new ProcessarNotificacoesPushCommand());
        }

        var enviosRepetidos = sender.Envios.Where(envio =>
            envio.Endpoint == endpointDono || envio.Endpoint == endpointCompartilhado).ToArray();
        Assert.Equal(esperadoCompartilhado ? 2 : 1, enviosRepetidos.Length);
    }

    private async Task<string> CriarEAutenticarUsuarioAsync()
    {
        var email = $"push-{Guid.NewGuid():N}@teste.com";
        var cadastro = await fixture.Client.PostAsJsonAsync(
            "/usuarios",
            new { nome = "Usuário push", email, senha = Senha });
        Assert.Equal(HttpStatusCode.OK, cadastro.StatusCode);

        var login = await fixture.Client.PostAsJsonAsync("/autenticacao/login", new { email, senha = Senha });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        return (await LerJsonAsync(login)).GetProperty("token").GetString()!;
    }

    private static HttpRequestMessage CriarRequisicao(HttpMethod metodo, string rota, string token)
    {
        var requisicao = new HttpRequestMessage(metodo, rota);
        requisicao.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return requisicao;
    }

    private async Task AssertAssinaturaExisteAsync(string endpoint)
    {
        using var escopo = fixture.Factory.Services.CreateScope();
        var contexto = escopo.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.True(await contexto.AssinaturasPush.AnyAsync(x => x.Endpoint == endpoint));
    }

    private async Task AssertAssinaturaNaoExisteAsync(string endpoint)
    {
        using var escopo = fixture.Factory.Services.CreateScope();
        var contexto = escopo.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.False(await contexto.AssinaturasPush.AnyAsync(x => x.Endpoint == endpoint));
    }

    private static async Task<JsonElement> LerJsonAsync(HttpResponseMessage resposta)
    {
        using var documento = await JsonDocument.ParseAsync(await resposta.Content.ReadAsStreamAsync());
        return documento.RootElement.Clone();
    }
}
