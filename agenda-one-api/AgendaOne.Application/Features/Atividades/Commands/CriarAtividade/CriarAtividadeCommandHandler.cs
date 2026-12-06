using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.Abstractions.Services;
using AgendaOne.Application.Common;
using AgendaOne.Application.DTOs;
using AgendaOne.Application.Exceptions;
using AgendaOne.Domain.Entities;
using MediatR;

namespace AgendaOne.Application.Features.Atividades.Commands.CriarAtividade;

public sealed class CriarAtividadeCommandHandler(
    IAtividadeRepository atividadeRepository,
    IRecorrenciaAtividadeRepository recorrenciaRepository,
    IAtividadeOcorrenciaRepository ocorrenciaRepository,
    IAgendaRepository agendaRepository,
    IUnitOfWork unitOfWork,
    IUsuarioAtual usuarioAtual,
    IConsultaFeriados consultaFeriados)
    : IRequestHandler<CriarAtividadeCommand, AtividadeDto>
{
    public async Task<AtividadeDto> Handle(
        CriarAtividadeCommand request,
        CancellationToken cancellationToken)
    {
        var usuarioId = usuarioAtual.UsuarioId
            ?? throw new UnauthorizedAccessException("Usuário não autenticado.");

        var agenda = await agendaRepository.ObterPorIdAsync(request.AgendaId, cancellationToken)
            ?? throw new KeyNotFoundException("Agenda não encontrada.");

        if (agenda.UsuarioId != usuarioId)
        {
            throw new ForbiddenException("Somente o dono pode cadastrar atividades.");
        }

        if (!agenda.PodeReceberAtividades())
        {
            throw new InvalidOperationException("Agenda inativa não permite cadastrar atividades.");
        }

        if (request.DataInicio <= DateTime.UtcNow)
        {
            throw new InvalidOperationException("A data de início da atividade deve ser futura.");
        }

        agenda.ValidarDuracao(request.DataFim - request.DataInicio);

        var atividade = new Atividade(
            agenda.Id,
            request.Titulo,
            request.Descricao,
            request.DataInicio,
            request.DataFim,
            request.PermiteConflito,
            request.AntecedenciaNotificacaoMinutos);

        RecorrenciaAtividade? recorrencia = null;
        IReadOnlyList<IntervaloOcorrencia> candidatos =
        [new IntervaloOcorrencia(atividade.DataInicio, atividade.DataFim)];
        IReadOnlyList<IntervaloOcorrencia> ocorrenciasEmFeriados = Array.Empty<IntervaloOcorrencia>();

        if (request.TipoRecorrencia.HasValue && request.DataFimRecorrencia.HasValue)
        {
            recorrencia = new RecorrenciaAtividade(
                atividade.Id,
                request.TipoRecorrencia.Value,
                request.DataFimRecorrencia.Value);
            var intervalosDaSerie = AtividadeOcorrencias.GerarIntervalos(atividade, recorrencia);
            var resultadoFeriados = await AtividadeFeriados.SepararAsync(
                consultaFeriados,
                agenda.PermiteFeriados,
                intervalosDaSerie,
                cancellationToken);
            candidatos = resultadoFeriados.Ativas;
            ocorrenciasEmFeriados = resultadoFeriados.Ignoradas;
        }
        else
        {
            await AtividadeFeriados.ValidarAsync(
                consultaFeriados,
                agenda.PermiteFeriados,
                candidatos,
                cancellationToken);
        }

        if (!atividade.PermiteConflito)
        {
            var existeConflito = await AtividadeConflito.ExisteAsync(
                atividadeRepository,
                recorrenciaRepository,
                ocorrenciaRepository,
                agenda.Id,
                candidatos,
                null,
                cancellationToken);

            if (existeConflito)
            {
                throw new InvalidOperationException(
                    "Já existe atividade em conflito no horário informado.");
            }
        }

        atividadeRepository.Adicionar(atividade);
        if (recorrencia is not null)
        {
            recorrenciaRepository.Adicionar(recorrencia);
            await AtividadeFeriados.RegistrarIgnoradasAsync(
                ocorrenciaRepository,
                atividade.Id,
                ocorrenciasEmFeriados,
                cancellationToken);
        }

        await unitOfWork.SalvarAlteracoesAsync(cancellationToken);

        return atividade.ParaDto(recorrente: recorrencia is not null);
    }
}
