using AgendaOne.Application.Abstractions.Services;
using AgendaOne.Domain.Common;
using AgendaOne.Domain.Entities;
using AgendaOne.Domain.Enums;
using AgendaOne.Infrastructure.Identity;
using AgendaOne.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AgendaOne.IntegrationTests;

[Collection(ApiCollection.Name)]
[Trait("RNF", "RNF05")]
[Trait("RegraNegocio", "RN-GER-02")]
public sealed class ExpurgoIntegrationTests(AgendaOneApiFixture fixture)
{
    [Fact]
    public async Task Deve_expurgar_usuario_e_todos_os_dados_vinculados()
    {
        var agora = DateTime.UtcNow;
        var antigo = agora.AddDays(-100);

        var dono = CriarUsuario("Dono");
        var participante = CriarUsuario("Participante");

        var agenda = new Agenda(
            dono.Id,
            "Agenda do usuário expurgado",
            null,
            false,
            TimeSpan.FromMinutes(30),
            TimeSpan.FromHours(2));

        var inicio = agora.AddDays(1);
        var atividade = new Atividade(
            agenda.Id,
            "Atividade",
            null,
            inicio,
            inicio.AddHours(1),
            false,
            null);

        var recorrencia = new RecorrenciaAtividade(
            atividade.Id,
            TipoRecorrencia.Semanal,
            inicio.AddDays(30));

        var compartilhamento = new AgendaCompartilhamento(agenda.Id, participante.Id);

        dono.Excluir();
        DefinirDataExclusao(dono, antigo);

        using (var escopo = fixture.Factory.Services.CreateScope())
        {
            var contexto = escopo.ServiceProvider.GetRequiredService<AppDbContext>();

            contexto.Usuarios.AddRange(dono, participante);
            contexto.Users.AddRange(CriarCredencial(dono), CriarCredencial(participante));
            contexto.Agendas.Add(agenda);
            contexto.Atividades.Add(atividade);
            contexto.RecorrenciaAtividades.Add(recorrencia);
            contexto.AgendaCompartilhamentos.Add(compartilhamento);

            await contexto.SaveChangesAsync();
        }

        var resultado = await ExpurgarAsync(agora.AddDays(-90), 100);

        Assert.Equal(new ResultadoExpurgo(1, 1, 1, 1, 1, 1), resultado);

        using (var escopo = fixture.Factory.Services.CreateScope())
        {
            var contexto = escopo.ServiceProvider.GetRequiredService<AppDbContext>();

            Assert.False(await contexto.Usuarios.AnyAsync(usuario => usuario.Id == dono.Id));
            Assert.False(await contexto.Users.AnyAsync(usuario => usuario.Id == dono.Id));
            Assert.False(await contexto.Agendas.AnyAsync(item => item.Id == agenda.Id));
            Assert.False(await contexto.Atividades.AnyAsync(item => item.Id == atividade.Id));
            Assert.False(await contexto.RecorrenciaAtividades.AnyAsync(item => item.Id == recorrencia.Id));
            Assert.False(await contexto.AgendaCompartilhamentos.AnyAsync(item => item.Id == compartilhamento.Id));

            Assert.True(await contexto.Usuarios.AnyAsync(usuario => usuario.Id == participante.Id));
            Assert.True(await contexto.Users.AnyAsync(usuario => usuario.Id == participante.Id));
        }

        var segundaExecucao = await ExpurgarAsync(agora.AddDays(-90), 100);

        Assert.Equal(new ResultadoExpurgo(0, 0, 0, 0, 0, 0), segundaExecucao);
    }

    [Fact]
    public async Task Deve_respeitar_o_limite_de_retencao_e_cascatas()
    {
        var agora = DateTime.UtcNow;
        var antigo = agora.AddDays(-100);

        var dono = CriarUsuario("Dono");
        var participante = CriarUsuario("Participante");
        var participante2 = CriarUsuario("Participante 2");

        var agendaAtiva = new Agenda(
            dono.Id,
            "Agenda ativa",
            null,
            false,
            TimeSpan.FromMinutes(30),
            TimeSpan.FromHours(2));

        var agendaExpirada = new Agenda(
            dono.Id,
            "Agenda expirada",
            null,
            false,
            TimeSpan.FromMinutes(30),
            TimeSpan.FromHours(2));

        var inicio = agora.AddDays(1);

        var atividadeAntiga = new Atividade(
            agendaAtiva.Id,
            "Atividade antiga",
            null,
            inicio,
            inicio.AddHours(1),
            false,
            null);

        var atividadeRecente = new Atividade(
            agendaAtiva.Id,
            "Atividade recente",
            null,
            inicio.AddHours(2),
            inicio.AddHours(3),
            false,
            null);

        var atividadeDaAgendaExpirada = new Atividade(
            agendaExpirada.Id,
            "Atividade da agenda expirada",
            null,
            inicio.AddHours(4),
            inicio.AddHours(5),
            false,
            null);

        var recorrenciaAntiga = new RecorrenciaAtividade(
            atividadeAntiga.Id,
            TipoRecorrencia.Diaria,
            inicio.AddDays(30));

        var compartilhamentoAgendaExpirada = new AgendaCompartilhamento(
            agendaExpirada.Id,
            participante2.Id);

        var compartilhamentoExpirado = new AgendaCompartilhamento(
            agendaAtiva.Id,
            participante.Id);

        atividadeAntiga.Excluir();
        DefinirDataExclusao(atividadeAntiga, antigo);

        atividadeRecente.Excluir();
        DefinirDataExclusao(atividadeRecente, agora);

        agendaExpirada.Excluir();
        DefinirDataExclusao(agendaExpirada, antigo);

        compartilhamentoExpirado.Excluir();
        DefinirDataExclusao(compartilhamentoExpirado, antigo);

        using (var escopo = fixture.Factory.Services.CreateScope())
        {
            var contexto = escopo.ServiceProvider.GetRequiredService<AppDbContext>();

            contexto.Usuarios.AddRange(dono, participante, participante2);
            contexto.Agendas.AddRange(agendaAtiva, agendaExpirada);
            contexto.Atividades.AddRange(
                atividadeAntiga,
                atividadeRecente,
                atividadeDaAgendaExpirada);
            contexto.RecorrenciaAtividades.Add(recorrenciaAntiga);
            contexto.AgendaCompartilhamentos.AddRange(
                compartilhamentoAgendaExpirada,
                compartilhamentoExpirado);

            await contexto.SaveChangesAsync();
        }

        var resultado = await ExpurgarAsync(agora.AddDays(-90), 100);

        Assert.Equal(new ResultadoExpurgo(0, 0, 1, 2, 1, 2), resultado);

        using (var escopo = fixture.Factory.Services.CreateScope())
        {
            var contexto = escopo.ServiceProvider.GetRequiredService<AppDbContext>();

            Assert.False(await contexto.Agendas.AnyAsync(item => item.Id == agendaExpirada.Id));
            Assert.False(await contexto.Atividades.AnyAsync(item => item.Id == atividadeAntiga.Id));
            Assert.False(await contexto.Atividades.AnyAsync(item => item.Id == atividadeDaAgendaExpirada.Id));
            Assert.False(await contexto.RecorrenciaAtividades.AnyAsync(item => item.Id == recorrenciaAntiga.Id));
            Assert.False(await contexto.AgendaCompartilhamentos.AnyAsync(item => item.Id == compartilhamentoAgendaExpirada.Id));
            Assert.False(await contexto.AgendaCompartilhamentos.AnyAsync(item => item.Id == compartilhamentoExpirado.Id));

            Assert.True(await contexto.Agendas.AnyAsync(item => item.Id == agendaAtiva.Id));
            Assert.True(await contexto.Atividades.AnyAsync(item => item.Id == atividadeRecente.Id));
        }
    }

    private async Task<ResultadoExpurgo> ExpurgarAsync(DateTime limite, int tamanhoLote)
    {
        using var escopo = fixture.Factory.Services.CreateScope();
        var expurgador = escopo.ServiceProvider.GetRequiredService<IExpurgadorDados>();

        return await expurgador.ExpurgarAsync(limite, tamanhoLote, CancellationToken.None);
    }

    private static Usuario CriarUsuario(string nome)
        => new(nome, $"{Guid.NewGuid():N}@teste.com");

    private static AppUser CriarCredencial(Usuario usuario)
        => new()
        {
            Id = usuario.Id,
            UserName = usuario.Email,
            Email = usuario.Email
        };

    private static void DefinirDataExclusao(EntidadeBase entidade, DateTime data)
    {
        var propriedade = typeof(EntidadeBase).GetProperty(nameof(EntidadeBase.ExcluidoEm));

        Assert.NotNull(propriedade);
        propriedade.SetValue(entidade, data);
    }
}
