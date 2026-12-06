using AgendaOne.Domain.Common;
using AgendaOne.Domain.Enums;

namespace AgendaOne.Domain.Entities;

public sealed class RecorrenciaAtividade : EntidadeAtiva
{
    public Guid AtividadeId { get; private set; }
    public TipoRecorrencia TipoRecorrencia { get; private set; }
    public DateTime DataFim { get; private set; }

    private RecorrenciaAtividade()
    {
    }

    public RecorrenciaAtividade(Guid atividadeId, TipoRecorrencia tipoRecorrencia, DateTime dataFim)
    {
        if (atividadeId == Guid.Empty)
        {
            throw new ArgumentException("A atividade é obrigatória.", nameof(atividadeId));
        }

        AtividadeId = atividadeId;

        DefinirTipoRecorrencia(tipoRecorrencia);
        DefinirDataFim(dataFim);
    }

    public void Atualizar(TipoRecorrencia tipoRecorrencia, DateTime dataFim)
    {
        DefinirTipoRecorrencia(tipoRecorrencia);
        DefinirDataFim(dataFim);
        MarcarComoAtualizado();
    }

    public void Encerrar()
    {
        Inativar();
    }

    private void DefinirTipoRecorrencia(TipoRecorrencia tipoRecorrencia)
    {
        if (!Enum.IsDefined(tipoRecorrencia))
        {
            throw new ArgumentOutOfRangeException(nameof(tipoRecorrencia), "O tipo de recorrência é inválido.");
        }

        TipoRecorrencia = tipoRecorrencia;
    }

    private void DefinirDataFim(DateTime dataFim)
    {
        if (dataFim == default)
        {
            throw new ArgumentException("A data de fim da recorrência é obrigatória.", nameof(dataFim));
        }

        DataFim = dataFim;
    }
}
