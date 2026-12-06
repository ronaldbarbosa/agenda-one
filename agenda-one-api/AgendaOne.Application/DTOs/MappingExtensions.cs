using AgendaOne.Domain.Entities;

namespace AgendaOne.Application.DTOs;

public static class MappingExtensions
{
    public static AgendaDto ParaDto(this Agenda agenda) =>
        new(
            agenda.Id,
            agenda.UsuarioId,
            agenda.Titulo,
            agenda.Descricao,
            agenda.PermiteFeriados,
            agenda.DuracaoMinimaAtividade,
            agenda.DuracaoMaximaAtividade,
            agenda.Ativo,
            agenda.CriadoEm,
            agenda.AtualizadoEm,
            agenda.NotificarCompartilhados);

    public static UsuarioDto ParaDto(this Usuario usuario) =>
        new(
            usuario.Id,
            usuario.Nome,
            usuario.Email,
            usuario.Ativo);

    public static AgendaCompartilhamentoDto ParaDto(this AgendaCompartilhamento compartilhamento) =>
        new(
            compartilhamento.Id,
            compartilhamento.AgendaId,
            compartilhamento.UsuarioId,
            compartilhamento.Ativo);

    public static AtividadeDto ParaDto(
        this Atividade atividade,
        IReadOnlyList<OcorrenciaDto>? ocorrencias = null,
        bool recorrente = false) =>
        new(
            atividade.Id,
            atividade.AgendaId,
            atividade.Titulo,
            atividade.Descricao,
            atividade.DataInicio,
            atividade.DataFim,
            atividade.Status,
            atividade.PermiteConflito,
            atividade.AntecedenciaNotificacaoMinutos,
            atividade.CriadoEm,
            atividade.AtualizadoEm,
            ocorrencias ?? Array.Empty<OcorrenciaDto>(),
            recorrente);

    public static RecorrenciaDto ParaDto(this RecorrenciaAtividade recorrencia) =>
        new(
            recorrencia.Id,
            recorrencia.AtividadeId,
            recorrencia.TipoRecorrencia,
            recorrencia.DataFim,
            recorrencia.Ativo);
}
