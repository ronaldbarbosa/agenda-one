using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.Abstractions.Services;
using AgendaOne.Application.Common;
using AgendaOne.Application.DTOs;
using AgendaOne.Application.Exceptions;
using AgendaOne.Domain.Entities;
using MediatR;

namespace AgendaOne.Application.Features.Atividades.Commands.AtualizarAtividade;

public sealed class AtualizarAtividadeCommandHandler(
    IAtividadeRepository atividadeRepository,
    IRecorrenciaAtividadeRepository recorrenciaRepository,
    IAtividadeOcorrenciaRepository ocorrenciaRepository,
    IAgendaRepository agendaRepository,
    IUnitOfWork unitOfWork,
    IUsuarioAtual usuarioAtual,
    IConsultaFeriados consultaFeriados)
    : IRequestHandler<AtualizarAtividadeCommand, AtividadeDto>
{
    public async Task<AtividadeDto> Handle(
        AtualizarAtividadeCommand request,
        CancellationToken cancellationToken)
    {
        var usuarioId = usuarioAtual.UsuarioId
            ?? throw new UnauthorizedAccessException("Usuário não autenticado.");

        var atividade = await atividadeRepository.ObterParaAtualizacaoAsync(
            request.Id,
            cancellationToken)
            ?? throw new KeyNotFoundException("Atividade não encontrada.");

        var agenda = await agendaRepository.ObterPorIdAsync(
            atividade.AgendaId,
            cancellationToken)
            ?? throw new KeyNotFoundException("Agenda não encontrada.");

        if (agenda.UsuarioId != usuarioId)
        {
            throw new ForbiddenException("Somente o dono pode editar atividades.");
        }

        if (!agenda.PodeReceberAtividades())
        {
            throw new InvalidOperationException("Agenda inativa não permite edição.");
        }

        agenda.ValidarDuracao(request.DataFim - request.DataInicio);

        var recorrencia = await recorrenciaRepository.ObterPorAtividadeAsync(
            atividade.Id,
            cancellationToken);
        var candidata = new Atividade(
            atividade.AgendaId,
            request.Titulo,
            request.Descricao,
            request.DataInicio,
            request.DataFim,
            request.PermiteConflito,
            request.AntecedenciaNotificacaoMinutos);
        IReadOnlyList<IntervaloOcorrencia> candidatos =
            AtividadeOcorrencias.GerarIntervalos(candidata, recorrencia);
        IReadOnlyList<IntervaloOcorrencia> ocorrenciasEmFeriados = Array.Empty<IntervaloOcorrencia>();

        if (recorrencia?.Ativo == true)
        {
            var resultadoFeriados = await AtividadeFeriados.SepararAsync(
                consultaFeriados,
                agenda.PermiteFeriados,
                candidatos,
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

        if (!request.PermiteConflito)
        {
            var existeConflito = await AtividadeConflito.ExisteAsync(
                atividadeRepository,
                recorrenciaRepository,
                ocorrenciaRepository,
                atividade.AgendaId,
                candidatos,
                atividade.Id,
                cancellationToken);

            if (existeConflito)
            {
                throw new InvalidOperationException(
                    "Já existe atividade em conflito no horário informado.");
            }
        }

        atividade.Atualizar(
            request.Titulo,
            request.Descricao,
            request.DataInicio,
            request.DataFim,
            request.PermiteConflito,
            request.AntecedenciaNotificacaoMinutos);

        var excecoesIndividuais = await ocorrenciaRepository.ListarParaAtualizacaoAsync(
            atividade.Id,
            cancellationToken);
        foreach (var excecao in excecoesIndividuais)
        {
            excecao.LimparAlteracaoIndividual();
        }

        if (recorrencia?.Ativo == true)
        {
            await AtividadeFeriados.RegistrarIgnoradasAsync(
                ocorrenciaRepository,
                atividade.Id,
                ocorrenciasEmFeriados,
                cancellationToken);
        }

        await unitOfWork.SalvarAlteracoesAsync(cancellationToken);

        return atividade.ParaDto(recorrente: recorrencia?.Ativo == true);
    }
}
