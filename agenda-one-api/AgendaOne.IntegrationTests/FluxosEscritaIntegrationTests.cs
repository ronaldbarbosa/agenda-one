using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace AgendaOne.IntegrationTests;

[Collection(ApiCollection.Name)]
[Trait("RNF", "RNF03")]
[Trait("RegraNegocio", "RN-AGE-02")]
[Trait("RegraNegocio", "RN-ATI-06")]
[Trait("RegraNegocio", "RN-REC-03")]
public sealed class FluxosEscritaIntegrationTests(AgendaOneApiFixture fixture)
{
    [Fact]
    public async Task Deve_executar_fluxo_de_escrita_de_agenda_e_compartilhamento()
    {
        var dono = await IntegrationTestSupport.CriarUsuarioAutenticadoAsync(fixture.Client);
        var convidado = await IntegrationTestSupport.CriarUsuarioAutenticadoAsync(fixture.Client);
        var agenda = await IntegrationTestSupport.CriarAgendaAsync(
            fixture.Client,
            dono.Token,
            "Trabalho");
        var agendaId = agenda.GetProperty("id").GetGuid();

        var obter = await IntegrationTestSupport.EnviarAsync(
            fixture.Client,
            HttpMethod.Get,
            $"/agendas/{agendaId}",
            dono.Token);
        Assert.Equal(HttpStatusCode.OK, obter.StatusCode);
        Assert.Equal("Trabalho", (await IntegrationTestSupport.LerJsonAsync(obter)).GetProperty("titulo").GetString());

        var atualizar = await IntegrationTestSupport.EnviarAsync(
            fixture.Client,
            HttpMethod.Put,
            $"/agendas/{agendaId}",
            dono.Token,
            new
            {
                titulo = "Trabalho atualizado",
                descricao = "Descrição atualizada",
                permiteFeriados = true,
                duracaoMinimaAtividade = TimeSpan.FromMinutes(15),
                duracaoMaximaAtividade = TimeSpan.FromHours(4),
                notificarCompartilhados = true,
            });
        Assert.Equal(HttpStatusCode.OK, atualizar.StatusCode);
        var atualizada = await IntegrationTestSupport.LerJsonAsync(atualizar);
        Assert.Equal("Trabalho atualizado", atualizada.GetProperty("titulo").GetString());
        Assert.Equal("Descrição atualizada", atualizada.GetProperty("descricao").GetString());
        Assert.True(atualizada.GetProperty("permiteFeriados").GetBoolean());
        Assert.True(atualizada.GetProperty("notificarCompartilhados").GetBoolean());

        var compartilhar = await IntegrationTestSupport.EnviarAsync(
            fixture.Client,
            HttpMethod.Post,
            $"/agendas/{agendaId}/compartilhamentos",
            dono.Token,
            new { email = convidado.Email });
        Assert.Equal(HttpStatusCode.OK, compartilhar.StatusCode);
        var compartilhamento = await IntegrationTestSupport.LerJsonAsync(compartilhar);
        Assert.Equal(convidado.Id, compartilhamento.GetProperty("usuarioId").GetGuid());
        Assert.True(compartilhamento.GetProperty("ativo").GetBoolean());

        var listarCompartilhamentos = await IntegrationTestSupport.EnviarAsync(
            fixture.Client,
            HttpMethod.Get,
            $"/agendas/{agendaId}/compartilhamentos",
            dono.Token);
        Assert.Equal(HttpStatusCode.OK, listarCompartilhamentos.StatusCode);
        var compartilhamentos = await IntegrationTestSupport.LerJsonAsync(listarCompartilhamentos);
        Assert.Contains(
            compartilhamentos.EnumerateArray(),
            item => item.GetProperty("email").GetString() == convidado.Email);

        var lerComoConvidado = await IntegrationTestSupport.EnviarAsync(
            fixture.Client,
            HttpMethod.Get,
            $"/agendas/{agendaId}",
            convidado.Token);
        Assert.Equal(HttpStatusCode.OK, lerComoConvidado.StatusCode);

        var editarComoConvidado = await IntegrationTestSupport.EnviarAsync(
            fixture.Client,
            HttpMethod.Put,
            $"/agendas/{agendaId}",
            convidado.Token,
            new
            {
                titulo = "Tentativa",
                descricao = (string?)null,
                permiteFeriados = false,
                duracaoMinimaAtividade = TimeSpan.FromMinutes(30),
                duracaoMaximaAtividade = TimeSpan.FromHours(2),
                notificarCompartilhados = false,
            });
        Assert.Equal(HttpStatusCode.Forbidden, editarComoConvidado.StatusCode);

        var revogar = await IntegrationTestSupport.EnviarAsync(
            fixture.Client,
            HttpMethod.Delete,
            $"/agendas/{agendaId}/compartilhamentos?email={Uri.EscapeDataString(convidado.Email)}",
            dono.Token);
        Assert.Equal(HttpStatusCode.NoContent, revogar.StatusCode);

        var lerAposRevogar = await IntegrationTestSupport.EnviarAsync(
            fixture.Client,
            HttpMethod.Get,
            $"/agendas/{agendaId}",
            convidado.Token);
        Assert.Equal(HttpStatusCode.NotFound, lerAposRevogar.StatusCode);

        var desativar = await IntegrationTestSupport.EnviarAsync(
            fixture.Client,
            HttpMethod.Patch,
            $"/agendas/{agendaId}/ativacao",
            dono.Token,
            new { ativo = false });
        Assert.Equal(HttpStatusCode.OK, desativar.StatusCode);
        Assert.False((await IntegrationTestSupport.LerJsonAsync(desativar)).GetProperty("ativo").GetBoolean());

        var reativar = await IntegrationTestSupport.EnviarAsync(
            fixture.Client,
            HttpMethod.Patch,
            $"/agendas/{agendaId}/ativacao",
            dono.Token,
            new { ativo = true });
        Assert.Equal(HttpStatusCode.OK, reativar.StatusCode);
        Assert.True((await IntegrationTestSupport.LerJsonAsync(reativar)).GetProperty("ativo").GetBoolean());

        var excluir = await IntegrationTestSupport.EnviarAsync(
            fixture.Client,
            HttpMethod.Delete,
            $"/agendas/{agendaId}",
            dono.Token);
        Assert.Equal(HttpStatusCode.NoContent, excluir.StatusCode);

        var obterAposExcluir = await IntegrationTestSupport.EnviarAsync(
            fixture.Client,
            HttpMethod.Get,
            $"/agendas/{agendaId}",
            dono.Token);
        Assert.Equal(HttpStatusCode.NotFound, obterAposExcluir.StatusCode);
    }

    [Fact]
    public async Task Deve_executar_fluxo_de_escrita_de_atividade_e_status()
    {
        var usuario = await IntegrationTestSupport.CriarUsuarioAutenticadoAsync(fixture.Client);
        var agenda = await IntegrationTestSupport.CriarAgendaAsync(fixture.Client, usuario.Token, "Atividades");
        var agendaId = agenda.GetProperty("id").GetGuid();
        var inicio = DateTime.UtcNow.AddDays(10).Date.AddHours(9);

        var criar = await IntegrationTestSupport.EnviarAsync(
            fixture.Client,
            HttpMethod.Post,
            "/atividades",
            usuario.Token,
            new
            {
                agendaId,
                titulo = "Planejamento",
                descricao = "Planejamento semanal",
                dataInicio = inicio,
                dataFim = inicio.AddHours(1),
                permiteConflito = false,
                antecedenciaNotificacaoMinutos = 10,
            });
        Assert.Equal(HttpStatusCode.OK, criar.StatusCode);
        var atividade = await IntegrationTestSupport.LerJsonAsync(criar);
        var atividadeId = atividade.GetProperty("id").GetGuid();
        Assert.Equal("Planejamento", atividade.GetProperty("titulo").GetString());
        Assert.Equal(1, atividade.GetProperty("status").GetInt32());
        Assert.False(atividade.GetProperty("recorrente").GetBoolean());

        var listar = await IntegrationTestSupport.EnviarAsync(
            fixture.Client,
            HttpMethod.Get,
            $"/atividades?agendaId={agendaId}&pagina=1&tamanhoPagina=20",
            usuario.Token);
        Assert.Equal(HttpStatusCode.OK, listar.StatusCode);
        var listagem = await IntegrationTestSupport.LerJsonAsync(listar);
        Assert.Contains(
            listagem.GetProperty("itens").EnumerateArray(),
            item => item.GetProperty("id").GetGuid() == atividadeId);

        var obter = await IntegrationTestSupport.EnviarAsync(
            fixture.Client,
            HttpMethod.Get,
            $"/atividades/{atividadeId}",
            usuario.Token);
        Assert.Equal(HttpStatusCode.OK, obter.StatusCode);
        Assert.Equal(atividadeId, (await IntegrationTestSupport.LerJsonAsync(obter)).GetProperty("id").GetGuid());

        var atualizar = await IntegrationTestSupport.EnviarAsync(
            fixture.Client,
            HttpMethod.Put,
            $"/atividades/{atividadeId}",
            usuario.Token,
            new
            {
                titulo = "Planejamento atualizado",
                descricao = "Nova descrição",
                dataInicio = inicio.AddMinutes(30),
                dataFim = inicio.AddMinutes(90),
                permiteConflito = true,
                antecedenciaNotificacaoMinutos = 5,
            });
        Assert.Equal(HttpStatusCode.OK, atualizar.StatusCode);
        var atualizada = await IntegrationTestSupport.LerJsonAsync(atualizar);
        Assert.Equal("Planejamento atualizado", atualizada.GetProperty("titulo").GetString());
        Assert.True(atualizada.GetProperty("permiteConflito").GetBoolean());
        Assert.Equal(5, atualizada.GetProperty("antecedenciaNotificacaoMinutos").GetInt32());

        var confirmar = await IntegrationTestSupport.EnviarAsync(
            fixture.Client,
            HttpMethod.Patch,
            $"/atividades/{atividadeId}/confirmacao",
            usuario.Token);
        Assert.Equal(HttpStatusCode.OK, confirmar.StatusCode);
        Assert.Equal(2, (await IntegrationTestSupport.LerJsonAsync(confirmar)).GetProperty("status").GetInt32());

        var concluir = await IntegrationTestSupport.EnviarAsync(
            fixture.Client,
            HttpMethod.Patch,
            $"/atividades/{atividadeId}/conclusao",
            usuario.Token);
        Assert.Equal(HttpStatusCode.OK, concluir.StatusCode);
        Assert.Equal(4, (await IntegrationTestSupport.LerJsonAsync(concluir)).GetProperty("status").GetInt32());

        var excluir = await IntegrationTestSupport.EnviarAsync(
            fixture.Client,
            HttpMethod.Delete,
            $"/atividades/{atividadeId}",
            usuario.Token);
        Assert.Equal(HttpStatusCode.NoContent, excluir.StatusCode);

        var obterAposExcluir = await IntegrationTestSupport.EnviarAsync(
            fixture.Client,
            HttpMethod.Get,
            $"/atividades/{atividadeId}",
            usuario.Token);
        Assert.Equal(HttpStatusCode.NotFound, obterAposExcluir.StatusCode);
    }

    [Fact]
    public async Task Deve_executar_fluxo_de_escrita_de_recorrencia_e_ocorrencia()
    {
        var usuario = await IntegrationTestSupport.CriarUsuarioAutenticadoAsync(fixture.Client);
        var agenda = await IntegrationTestSupport.CriarAgendaAsync(fixture.Client, usuario.Token, "Recorrência");
        var agendaId = agenda.GetProperty("id").GetGuid();
        var inicio = DateTime.UtcNow.AddDays(13).Date.AddHours(14);

        var criarAtividade = await IntegrationTestSupport.EnviarAsync(
            fixture.Client,
            HttpMethod.Post,
            "/atividades",
            usuario.Token,
            new
            {
                agendaId,
                titulo = "Série",
                descricao = (string?)null,
                dataInicio = inicio,
                dataFim = inicio.AddHours(1),
                permiteConflito = false,
                antecedenciaNotificacaoMinutos = (int?)null,
            });
        Assert.Equal(HttpStatusCode.OK, criarAtividade.StatusCode);
        var atividadeId = (await IntegrationTestSupport.LerJsonAsync(criarAtividade))
            .GetProperty("id")
            .GetGuid();

        var criarRecorrencia = await IntegrationTestSupport.EnviarAsync(
            fixture.Client,
            HttpMethod.Post,
            $"/atividades/{atividadeId}/recorrencia",
            usuario.Token,
            new { tipoRecorrencia = 2, dataFim = inicio.AddDays(21) });
        Assert.Equal(HttpStatusCode.OK, criarRecorrencia.StatusCode);
        var recorrencia = await IntegrationTestSupport.LerJsonAsync(criarRecorrencia);
        Assert.Equal(2, recorrencia.GetProperty("tipoRecorrencia").GetInt32());
        Assert.True(recorrencia.GetProperty("ativo").GetBoolean());

        var obterRecorrencia = await IntegrationTestSupport.EnviarAsync(
            fixture.Client,
            HttpMethod.Get,
            $"/atividades/{atividadeId}/recorrencia",
            usuario.Token);
        Assert.Equal(HttpStatusCode.OK, obterRecorrencia.StatusCode);

        var atualizarRecorrencia = await IntegrationTestSupport.EnviarAsync(
            fixture.Client,
            HttpMethod.Put,
            $"/atividades/{atividadeId}/recorrencia",
            usuario.Token,
            new { tipoRecorrencia = 3, dataFim = inicio.AddDays(28) });
        Assert.Equal(HttpStatusCode.OK, atualizarRecorrencia.StatusCode);
        Assert.Equal(
            3,
            (await IntegrationTestSupport.LerJsonAsync(atualizarRecorrencia))
                .GetProperty("tipoRecorrencia")
                .GetInt32());

        var intervaloInicio = inicio.AddDays(-1);
        var intervaloFim = inicio.AddDays(30);
        var obterComOcorrencias = await IntegrationTestSupport.EnviarAsync(
            fixture.Client,
            HttpMethod.Get,
            $"/atividades/{atividadeId}?dataInicio={Uri.EscapeDataString(intervaloInicio.ToString("O", CultureInfo.InvariantCulture))}&dataFim={Uri.EscapeDataString(intervaloFim.ToString("O", CultureInfo.InvariantCulture))}",
            usuario.Token);
        Assert.Equal(HttpStatusCode.OK, obterComOcorrencias.StatusCode);
        var ocorrencias = (await IntegrationTestSupport.LerJsonAsync(obterComOcorrencias))
            .GetProperty("ocorrencias");
        Assert.True(ocorrencias.GetArrayLength() > 0);
        var dataInicioOriginal = ocorrencias[0].GetProperty("dataInicioOriginal").GetDateTime();

        var atualizarOcorrencia = await IntegrationTestSupport.EnviarAsync(
            fixture.Client,
            HttpMethod.Put,
            $"/atividades/{atividadeId}/ocorrencias",
            usuario.Token,
            new
            {
                dataInicioOriginal,
                titulo = "Ocorrência ajustada",
                descricao = "Detalhe da ocorrência",
                dataInicio = dataInicioOriginal.AddHours(1),
                dataFim = dataInicioOriginal.AddHours(2),
                permiteConflito = true,
                antecedenciaNotificacaoMinutos = 5,
            });
        Assert.Equal(HttpStatusCode.OK, atualizarOcorrencia.StatusCode);
        var ocorrenciaAtualizada = await IntegrationTestSupport.LerJsonAsync(atualizarOcorrencia);
        Assert.Equal("Ocorrência ajustada", ocorrenciaAtualizada.GetProperty("titulo").GetString());
        Assert.True(ocorrenciaAtualizada.GetProperty("permiteConflito").GetBoolean());

        var excluirOcorrencia = await IntegrationTestSupport.EnviarAsync(
            fixture.Client,
            HttpMethod.Delete,
            $"/atividades/{atividadeId}/ocorrencias?dataInicioOriginal={Uri.EscapeDataString(dataInicioOriginal.ToString("O", CultureInfo.InvariantCulture))}",
            usuario.Token);
        Assert.Equal(HttpStatusCode.NoContent, excluirOcorrencia.StatusCode);

        var encerrarRecorrencia = await IntegrationTestSupport.EnviarAsync(
            fixture.Client,
            HttpMethod.Delete,
            $"/atividades/{atividadeId}/recorrencia",
            usuario.Token);
        Assert.Equal(HttpStatusCode.NoContent, encerrarRecorrencia.StatusCode);

        var obterEncerrada = await IntegrationTestSupport.EnviarAsync(
            fixture.Client,
            HttpMethod.Get,
            $"/atividades/{atividadeId}/recorrencia",
            usuario.Token);
        Assert.Equal(HttpStatusCode.OK, obterEncerrada.StatusCode);
        Assert.False((await IntegrationTestSupport.LerJsonAsync(obterEncerrada)).GetProperty("ativo").GetBoolean());

        var excluirAtividade = await IntegrationTestSupport.EnviarAsync(
            fixture.Client,
            HttpMethod.Delete,
            $"/atividades/{atividadeId}",
            usuario.Token);
        Assert.Equal(HttpStatusCode.NoContent, excluirAtividade.StatusCode);
    }
}
