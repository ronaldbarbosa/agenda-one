using AgendaOne.Domain.Common;

namespace AgendaOne.Domain.Entities;

public sealed class AtividadeOcorrencia : EntidadeBase
{
    public Guid AtividadeId { get; private set; }
    public DateTime DataInicioOriginal { get; private set; }
    public DateTime? DataInicio { get; private set; }
    public DateTime? DataFim { get; private set; }
    public string? Titulo { get; private set; }
    public string? Descricao { get; private set; }
    public bool? PermiteConflito { get; private set; }
    public int? AntecedenciaNotificacaoMinutos { get; private set; }
    public bool Removida { get; private set; }

    private AtividadeOcorrencia()
    {
    }

    public AtividadeOcorrencia(Guid atividadeId, DateTime dataInicioOriginal)
    {
        if (atividadeId == Guid.Empty)
        {
            throw new ArgumentException("A atividade é obrigatória.", nameof(atividadeId));
        }

        if (dataInicioOriginal == default)
        {
            throw new ArgumentException("A data original da ocorrência é obrigatória.", nameof(dataInicioOriginal));
        }

        AtividadeId = atividadeId;
        DataInicioOriginal = dataInicioOriginal;
    }

    public void Atualizar(
        string titulo,
        string? descricao,
        DateTime dataInicio,
        DateTime dataFim,
        bool permiteConflito,
        int? antecedenciaNotificacaoMinutos)
    {
        if (string.IsNullOrWhiteSpace(titulo))
        {
            throw new ArgumentException("O título é obrigatório.", nameof(titulo));
        }

        if (dataFim <= dataInicio)
        {
            throw new ArgumentException("A data de fim deve ser maior que a data de início.", nameof(dataFim));
        }

        if (antecedenciaNotificacaoMinutos < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(antecedenciaNotificacaoMinutos),
                "A antecedência da notificação não pode ser negativa.");
        }

        Titulo = titulo.Trim();
        Descricao = string.IsNullOrWhiteSpace(descricao) ? null : descricao.Trim();
        DataInicio = dataInicio;
        DataFim = dataFim;
        PermiteConflito = permiteConflito;
        AntecedenciaNotificacaoMinutos = antecedenciaNotificacaoMinutos;
        Removida = false;
        MarcarComoAtualizado();
    }

    public void Remover()
    {
        if (Removida)
        {
            return;
        }

        Removida = true;
        MarcarComoAtualizado();
    }

    public void LimparAlteracaoIndividual()
    {
        DataInicio = null;
        DataFim = null;
        Titulo = null;
        Descricao = null;
        PermiteConflito = null;
        AntecedenciaNotificacaoMinutos = null;
        Removida = false;
        MarcarComoAtualizado();
    }
}
