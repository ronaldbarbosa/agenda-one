namespace AgendaOne.Domain.Common;

public abstract class EntidadeAtiva : EntidadeBase
{
    public bool Ativo { get; protected set; } = true;

    public void Ativar()
    {
        if (Ativo)
        {
            return;
        }

        Ativo = true;
        MarcarComoAtualizado();
    }

    public void Inativar()
    {
        if (!Ativo)
        {
            return;
        }

        Ativo = false;
        MarcarComoAtualizado();
    }
}
