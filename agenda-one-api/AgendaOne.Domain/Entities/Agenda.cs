using AgendaOne.Domain.Common;

namespace AgendaOne.Domain.Entities;

public sealed class Agenda : EntidadeAtiva
{
    public Guid UsuarioId { get; private set; }
    public string Titulo { get; private set; } = string.Empty;
    public string? Descricao { get; private set; }
    public bool PermiteFeriados { get; private set; }
    public bool NotificarCompartilhados { get; private set; }
    public TimeSpan? DuracaoMinimaAtividade { get; private set; }
    public TimeSpan? DuracaoMaximaAtividade { get; private set; }

    private Agenda()
    {
    }

    public Agenda(
        Guid usuarioId,
        string titulo,
        string? descricao,
        bool permiteFeriados,
        TimeSpan? duracaoMinimaAtividade,
        TimeSpan? duracaoMaximaAtividade,
        bool notificarCompartilhados = false)
    {
        if (usuarioId == Guid.Empty)
        {
            throw new ArgumentException("O usuário é obrigatório.", nameof(usuarioId));
        }

        UsuarioId = usuarioId;

        DefinirTitulo(titulo);
        DefinirDescricao(descricao);
        DefinirDuracaoAtividade(duracaoMinimaAtividade, duracaoMaximaAtividade);

        PermiteFeriados = permiteFeriados;
        NotificarCompartilhados = notificarCompartilhados;
    }

    public void Atualizar(
        string titulo,
        string? descricao,
        bool permiteFeriados,
        TimeSpan? duracaoMinimaAtividade,
        TimeSpan? duracaoMaximaAtividade,
        bool notificarCompartilhados = false)
    {
        DefinirTitulo(titulo);
        DefinirDescricao(descricao);
        DefinirDuracaoAtividade(duracaoMinimaAtividade, duracaoMaximaAtividade);

        PermiteFeriados = permiteFeriados;
        NotificarCompartilhados = notificarCompartilhados;
        MarcarComoAtualizado();
    }

    public bool PodeReceberAtividades()
    {
        return Ativo && !FoiExcluido;
    }

    public void ValidarDuracao(TimeSpan duracao)
    {
        if ((DuracaoMinimaAtividade.HasValue && duracao < DuracaoMinimaAtividade.Value) ||
            (DuracaoMaximaAtividade.HasValue && duracao > DuracaoMaximaAtividade.Value))
        {
            throw new ArgumentOutOfRangeException(
                nameof(duracao),
                "A duração da atividade está fora dos limites configurados na agenda.");
        }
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

    private void DefinirDuracaoAtividade(TimeSpan? duracaoMinimaAtividade, TimeSpan? duracaoMaximaAtividade)
    {
        if (duracaoMinimaAtividade.HasValue && duracaoMinimaAtividade.Value <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(duracaoMinimaAtividade), "A duração mínima deve ser positiva.");
        }

        if (duracaoMaximaAtividade.HasValue && duracaoMaximaAtividade.Value <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(duracaoMaximaAtividade),
                "A duração máxima deve ser positiva.");
        }

        if (duracaoMinimaAtividade.HasValue && duracaoMaximaAtividade.HasValue &&
            duracaoMaximaAtividade.Value < duracaoMinimaAtividade.Value)
        {
            throw new ArgumentOutOfRangeException(
                nameof(duracaoMaximaAtividade),
                "A duração máxima deve ser maior ou igual à duração mínima.");
        }

        DuracaoMinimaAtividade = duracaoMinimaAtividade;
        DuracaoMaximaAtividade = duracaoMaximaAtividade;
    }
}
