using AgendaOne.Domain.Entities;

namespace AgendaOne.UnitTests.Application.Atividades;

internal static class AtividadeFactory
{
    public static Agenda CriarAgenda(Guid usuarioId, bool ativo = true)
    {
        var agenda = new Agenda(
            usuarioId,
            "Trabalho",
            null,
            false,
            TimeSpan.FromMinutes(30),
            TimeSpan.FromHours(2));

        if (!ativo)
        {
            agenda.Inativar();
        }

        return agenda;
    }

    public static Atividade CriarAtividade(
        Guid agendaId,
        DateTime? dataInicio = null,
        DateTime? dataFim = null,
        bool permiteConflito = false)
    {
        var inicio = dataInicio ?? DateTime.UtcNow.AddHours(1);

        return new Atividade(
            agendaId,
            "Reunião",
            null,
            inicio,
            dataFim ?? inicio.AddHours(1),
            permiteConflito,
            null);
    }
}
