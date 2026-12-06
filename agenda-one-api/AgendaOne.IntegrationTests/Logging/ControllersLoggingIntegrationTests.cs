using System.Net.Http.Json;
using AgendaOne.IntegrationTests.Logging;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Logging;
using Xunit;

namespace AgendaOne.IntegrationTests;

[Collection(ApiCollection.Name)]
[Trait("RNF", "RNF04")]
public sealed class ControllersLoggingIntegrationTests(AgendaOneApiFixture fixture)
{
    [Fact]
    public async Task Deve_registrar_operacoes_de_escrita_sem_dados_sensiveis()
    {
        var coletor = new ColetorLogsProvider();
        using var factory = fixture.Factory.WithWebHostBuilder(builder =>
            builder.ConfigureLogging(logging =>
            {
                logging.ClearProviders();
                logging.AddProvider(coletor);
                logging.SetMinimumLevel(LogLevel.Information);
            }));
        using var client = factory.CreateClient();

        var email = $"usuario-{Guid.NewGuid():N}@teste.com";
        var criacao = await client.PostAsJsonAsync(
            "/usuarios",
            new { nome = "Usuário Logs", email, senha = IntegrationTestSupport.Senha });
        Assert.Equal(System.Net.HttpStatusCode.OK, criacao.StatusCode);

        var usuario = await IntegrationTestSupport.CriarUsuarioAutenticadoAsync(client);
        var agenda = await IntegrationTestSupport.CriarAgendaAsync(
            client,
            usuario.Token,
            "Agenda de logs");
        var agendaId = agenda.GetProperty("id").GetGuid();

        var atualizacao = await IntegrationTestSupport.EnviarAsync(
            client,
            HttpMethod.Put,
            $"/agendas/{agendaId}",
            usuario.Token,
            new
            {
                titulo = "Agenda de logs atualizada",
                descricao = (string?)null,
                permiteFeriados = false,
                duracaoMinimaAtividade = TimeSpan.FromMinutes(30),
                duracaoMaximaAtividade = TimeSpan.FromHours(2),
                notificarCompartilhados = false,
            });
        Assert.Equal(System.Net.HttpStatusCode.OK, atualizacao.StatusCode);

        var entradas = coletor.Entradas.ToList();

        Assert.Contains(
            entradas,
            entrada => entrada.Categoria == "AgendaOne.Api.Controllers.AgendaController" &&
                entrada.Mensagem.Contains("criada"));
        Assert.Contains(
            entradas,
            entrada => entrada.Categoria == "AgendaOne.Api.Controllers.AgendaController" &&
                entrada.Mensagem.Contains("atualizada"));
        Assert.Contains(
            entradas,
            entrada => entrada.Categoria == "AgendaOne.Api.Controllers.UsuarioController" &&
                entrada.Mensagem.Contains("Conta criada"));
        Assert.Contains(
            entradas,
            entrada => entrada.Categoria == "AgendaOne.Api.Controllers.AutenticacaoController" &&
                entrada.Mensagem.Contains("Login concluído"));

        Assert.DoesNotContain(entradas, entrada => entrada.Mensagem.Contains(IntegrationTestSupport.Senha));
        Assert.DoesNotContain(entradas, entrada => entrada.Mensagem.Contains(email));
        Assert.DoesNotContain(entradas, entrada => entrada.Mensagem.Contains(usuario.Token));
    }
}
