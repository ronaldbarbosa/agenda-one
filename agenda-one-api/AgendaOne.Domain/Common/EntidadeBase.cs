namespace AgendaOne.Domain.Common;

public abstract class EntidadeBase
{
    public Guid Id { get; protected set; } = Guid.NewGuid();
    public DateTime CriadoEm { get; protected set; } = DateTime.UtcNow;
    public DateTime? AtualizadoEm { get; protected set; }
    public bool FoiExcluido { get; protected set; }
    public DateTime? ExcluidoEm { get; protected set; }

    public void Excluir()
    {
        if (FoiExcluido)
        {
            return;
        }

        FoiExcluido = true;
        ExcluidoEm = DateTime.UtcNow;
        MarcarComoAtualizado();
    }

    protected void MarcarComoAtualizado()
    {
        AtualizadoEm = DateTime.UtcNow;
    }
}
