using AgendaOne.Domain.Common;

namespace AgendaOne.Domain.Entities;

public sealed class AgendaCompartilhamento : EntidadeAtiva
{
    public Guid AgendaId { get; private set; }
    public Guid UsuarioId { get; private set; }

    private AgendaCompartilhamento()
    {
    }

    public AgendaCompartilhamento(Guid agendaId, Guid usuarioId)
    {
        if (agendaId == Guid.Empty)
        {
            throw new ArgumentException("A agenda é obrigatória.", nameof(agendaId));
        }

        if (usuarioId == Guid.Empty)
        {
            throw new ArgumentException("O usuário é obrigatório.", nameof(usuarioId));
        }

        AgendaId = agendaId;
        UsuarioId = usuarioId;
    }
}
