using AgendaOne.Domain.Common;
using AgendaOne.Domain.Enums;

namespace AgendaOne.Domain.Entities;

public sealed class Atividade : EntidadeBase
{
    public Guid AgendaId { get; private set; }
    public string Titulo { get; private set; } = string.Empty;
    public string? Descricao { get; private set; }
    public DateTime DataInicio { get; private set; }
    public DateTime DataFim { get; private set; }
    public StatusAtividade Status { get; private set; } = StatusAtividade.Agendado;
    public bool PermiteConflito { get; private set; }
    public int? AntecedenciaNotificacaoMinutos { get; private set; }

    private Atividade()
    {
    }

    public Atividade(
        Guid agendaId,
        string titulo,
        string? descricao,
        DateTime dataInicio,
        DateTime dataFim,
        bool permiteConflito,
        int? antecedenciaNotificacaoMinutos)
    {
        if (agendaId == Guid.Empty)
        {
            throw new ArgumentException("A agenda é obrigatória.", nameof(agendaId));
        }

        AgendaId = agendaId;

        DefinirTitulo(titulo);
        DefinirDescricao(descricao);
        DefinirPeriodo(dataInicio, dataFim);
        DefinirAntecedenciaNotificacao(antecedenciaNotificacaoMinutos);

        PermiteConflito = permiteConflito;
    }

    public TimeSpan Duracao => DataFim - DataInicio;

    public void Atualizar(
        string titulo,
        string? descricao,
        DateTime dataInicio,
        DateTime dataFim,
        bool permiteConflito,
        int? antecedenciaNotificacaoMinutos)
    {
        DefinirTitulo(titulo);
        DefinirDescricao(descricao);
        DefinirPeriodo(dataInicio, dataFim);
        DefinirAntecedenciaNotificacao(antecedenciaNotificacaoMinutos);

        PermiteConflito = permiteConflito;
        MarcarComoAtualizado();
    }

    public void Confirmar()
    {
        if (Status != StatusAtividade.Agendado)
        {
            throw new InvalidOperationException("Somente atividades agendadas podem ser confirmadas.");
        }

        Status = StatusAtividade.Confirmado;
        MarcarComoAtualizado();
    }

    public void Concluir()
    {
        if (Status != StatusAtividade.Confirmado)
        {
            throw new InvalidOperationException("Somente atividades confirmadas podem ser concluídas.");
        }

        Status = StatusAtividade.Concluido;
        MarcarComoAtualizado();
    }

    public void Cancelar()
    {
        if (Status is not (StatusAtividade.Agendado or StatusAtividade.Confirmado))
        {
            throw new InvalidOperationException("Somente atividades agendadas ou confirmadas podem ser canceladas.");
        }

        Status = StatusAtividade.Cancelado;
        MarcarComoAtualizado();
    }

    public bool Sobrepoe(Atividade outra)
    {
        ArgumentNullException.ThrowIfNull(outra);

        return DataInicio < outra.DataFim && outra.DataInicio < DataFim;
    }

    private void DefinirTitulo(string titulo)
    {
        if (string.IsNullOrWhiteSpace(titulo))
        {
            throw new ArgumentException("O título é obrigatório.", nameof(titulo));
        }

        Titulo = titulo.Trim();
    }

    private void DefinirDescricao(string? descricao)
    {
        Descricao = string.IsNullOrWhiteSpace(descricao) ? null : descricao.Trim();
    }

    private void DefinirPeriodo(DateTime dataInicio, DateTime dataFim)
    {
        if (dataFim <= dataInicio)
        {
            throw new ArgumentException("A data de fim deve ser maior que a data de início.", nameof(dataFim));
        }

        DataInicio = dataInicio;
        DataFim = dataFim;
    }

    private void DefinirAntecedenciaNotificacao(int? antecedenciaMinutos)
    {
        if (antecedenciaMinutos is < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(antecedenciaMinutos),
                "A antecedência da notificação não pode ser negativa.");
        }

        AntecedenciaNotificacaoMinutos = antecedenciaMinutos;
    }
}
