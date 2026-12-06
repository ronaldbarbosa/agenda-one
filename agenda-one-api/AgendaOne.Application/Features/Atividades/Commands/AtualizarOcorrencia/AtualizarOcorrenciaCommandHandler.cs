using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.Abstractions.Services;
using AgendaOne.Application.Common;
using AgendaOne.Application.DTOs;
using AgendaOne.Application.Exceptions;
using AgendaOne.Domain.Entities;
using MediatR;

namespace AgendaOne.Application.Features.Atividades.Commands.AtualizarOcorrencia;

public sealed class AtualizarOcorrenciaCommandHandler(
    IAtividadeRepository atividadeRepository,
    IAtividadeOcorrenciaRepository ocorrenciaRepository,
    IRecorrenciaAtividadeRepository recorrenciaRepository,
    IAgendaRepository agendaRepository,
    IUnitOfWork unitOfWork,
    IUsuarioAtual usuarioAtual,
    IConsultaFeriados consultaFeriados)
    : IRequestHandler<AtualizarOcorrenciaCommand, OcorrenciaDto>
{
    public async Task<OcorrenciaDto> Handle(
        AtualizarOcorrenciaCommand request,
        CancellationToken cancellationToken)
    {
        var usuarioId = usuarioAtual.UsuarioId
            ?? throw new UnauthorizedAccessException("Usuário não autenticado.");

        var atividade = await atividadeRepository.ObterParaAtualizacaoAsync(
            request.AtividadeId,
            cancellationToken)
            ?? throw new KeyNotFoundException("Atividade não encontrada.");
        var agenda = await agendaRepository.ObterPorIdAsync(atividade.AgendaId, cancellationToken)
            ?? throw new KeyNotFoundException("Agenda não encontrada.");

        if (agenda.UsuarioId != usuarioId)
        {
            throw new ForbiddenException("Somente o dono pode editar atividades.");
        }

        if (!agenda.PodeReceberAtividades())
        {
            throw new InvalidOperationException("Agenda inativa não permite edição.");
        }

        var recorrencia = await recorrenciaRepository.ObterPorAtividadeAsync(
            atividade.Id,
            cancellationToken);
        if (recorrencia is null || !recorrencia.Ativo ||
            !AtividadeOcorrencias.GerarIntervalos(atividade, recorrencia)
                .Any(intervalo => intervalo.Inicio == request.DataInicioOriginal))
        {
            throw new KeyNotFoundException("Ocorrência recorrente não encontrada.");
        }

        if (request.DataInicio < atividade.DataInicio || request.DataInicio > recorrencia.DataFim)
        {
            throw new InvalidOperationException(
                "A data de início da ocorrência deve estar dentro do período da recorrência.");
        }

        agenda.ValidarDuracao(request.DataFim - request.DataInicio);
        var candidata = new Atividade(
            atividade.AgendaId,
            request.Titulo,
            request.Descricao,
            request.DataInicio,
            request.DataFim,
            request.PermiteConflito,
            request.AntecedenciaNotificacaoMinutos);
        var intervalo = new IntervaloOcorrencia(candidata.DataInicio, candidata.DataFim);
        await AtividadeFeriados.ValidarAsync(
            consultaFeriados,
            agenda.PermiteFeriados,
            [intervalo],
            cancellationToken);

        if (!request.PermiteConflito)
        {
            var excecoesDaSerie = await ocorrenciaRepository.ListarParaAtualizacaoAsync(
                atividade.Id,
                cancellationToken);
            var outrasOcorrenciasDaSerie = AtividadeOcorrencias.GerarDtoNoPeriodo(
                    atividade,
                    recorrencia,
                    DateTime.MinValue,
                    DateTime.MaxValue,
                    excecoesDaSerie)
                .Where(ocorrencia => ocorrencia.DataInicioOriginal != request.DataInicioOriginal)
                .Where(ocorrencia => !ocorrencia.PermiteConflito)
                .Select(ocorrencia => new IntervaloOcorrencia(
                    ocorrencia.DataInicio,
                    ocorrencia.DataFim));

            if (outrasOcorrenciasDaSerie.Any(outra =>
                    AtividadeOcorrencias.Sobrepoe(intervalo, outra)))
            {
                throw new InvalidOperationException("Já existe atividade em conflito no horário informado.");
            }

            var existeConflito = await AtividadeConflito.ExisteAsync(
                atividadeRepository,
                recorrenciaRepository,
                ocorrenciaRepository,
                atividade.AgendaId,
                [intervalo],
                atividade.Id,
                cancellationToken);
            if (existeConflito)
            {
                throw new InvalidOperationException("Já existe atividade em conflito no horário informado.");
            }
        }

        var ocorrencia = await ocorrenciaRepository.ObterAsync(
            atividade.Id,
            request.DataInicioOriginal,
            cancellationToken);
        if (ocorrencia is null)
        {
            ocorrencia = new AtividadeOcorrencia(atividade.Id, request.DataInicioOriginal);
            ocorrenciaRepository.Adicionar(ocorrencia);
        }

        ocorrencia.Atualizar(
            request.Titulo,
            request.Descricao,
            request.DataInicio,
            request.DataFim,
            request.PermiteConflito,
            request.AntecedenciaNotificacaoMinutos);

        await unitOfWork.SalvarAlteracoesAsync(cancellationToken);

        return new OcorrenciaDto(
            request.DataInicioOriginal,
            candidata.DataInicio,
            candidata.DataFim,
            candidata.Titulo,
            candidata.Descricao,
            candidata.PermiteConflito,
            candidata.AntecedenciaNotificacaoMinutos);
    }
}
