namespace AgendaOne.Domain.Entities;

public sealed class NotificacaoPushEnviada
{
    public Guid AssinaturaPushId { get; private set; }
    public Guid AtividadeId { get; private set; }
    public DateTime DataInicioOriginal { get; private set; }
    public DateTime DataInicioNotificada { get; private set; }
    public DateTime EnviadaEm { get; private set; } = DateTime.UtcNow;

    private NotificacaoPushEnviada()
    {
    }

    public NotificacaoPushEnviada(
        Guid assinaturaPushId,
        Guid atividadeId,
        DateTime dataInicioOriginal,
        DateTime dataInicioNotificada)
    {
        if (assinaturaPushId == Guid.Empty) throw new ArgumentException("A assinatura é obrigatória.", nameof(assinaturaPushId));
        if (atividadeId == Guid.Empty) throw new ArgumentException("A atividade é obrigatória.", nameof(atividadeId));
        if (dataInicioOriginal == default) throw new ArgumentException("A data original é obrigatória.", nameof(dataInicioOriginal));
        if (dataInicioNotificada == default) throw new ArgumentException("A data notificada é obrigatória.", nameof(dataInicioNotificada));

        AssinaturaPushId = assinaturaPushId;
        AtividadeId = atividadeId;
        DataInicioOriginal = dataInicioOriginal;
        DataInicioNotificada = dataInicioNotificada;
    }
}
