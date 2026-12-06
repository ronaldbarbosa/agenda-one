using System.Text.Json;
using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.Abstractions.Services;
using AgendaOne.Application.Common;
using AgendaOne.Domain.Entities;
using MediatR;

namespace AgendaOne.Application.Features.Notificacoes.Commands.ProcessarNotificacoesPush;

public sealed class ProcessarNotificacoesPushCommandHandler(
    INotificacoesPushConfiguracao configuracao,
    IExecucaoExclusiva execucaoExclusiva,
    IAtividadeRepository atividadeRepository,
    IAgendaRepository agendaRepository,
    IRecorrenciaAtividadeRepository recorrenciaRepository,
    IAtividadeOcorrenciaRepository ocorrenciaRepository,
    IAgendaCompartilhamentoRepository compartilhamentoRepository,
    IAssinaturaPushRepository assinaturaRepository,
    INotificacaoPushEnviadaRepository notificacaoRepository,
    INotificacoesPushSender sender,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : IRequestHandler<ProcessarNotificacoesPushCommand, ResultadoProcessamentoNotificacoesPush>
{
    private static readonly TimeSpan RetencaoEntregas = TimeSpan.FromDays(90);
    private const string ChaveBloqueio = "agendaone-notificacoes-push";

    public async Task<ResultadoProcessamentoNotificacoesPush> Handle(
        ProcessarNotificacoesPushCommand request,
        CancellationToken cancellationToken)
    {
        if (!configuracao.Habilitado)
        {
            return new ResultadoProcessamentoNotificacoesPush(0, 0, 0, false);
        }

        var agora = timeProvider.GetUtcNow().UtcDateTime;
        var intervalo = TimeSpan.FromSeconds(Math.Clamp(configuracao.IntervaloSegundos, 5, 300));
        var resultado = new ResultadoProcessamentoNotificacoesPush(0, 0, 0, false);

        var executado = await execucaoExclusiva.ExecutarAsync(
            ChaveBloqueio,
            async ct => resultado = await ProcessarAsync(agora, intervalo, ct),
            cancellationToken);

        return executado ? resultado with { Executado = true } : resultado;
    }

    private async Task<ResultadoProcessamentoNotificacoesPush> ProcessarAsync(
        DateTime agora,
        TimeSpan intervalo,
        CancellationToken cancellationToken)
    {
        var atividades = await atividadeRepository.ListarParaNotificacaoAsync(cancellationToken);
        var notificacoesEnviadas = 0;
        var assinaturasExpiradas = 0;
        var falhasEnvio = 0;
        var periodoInicio = agora - intervalo;
        var periodoFim = agora.AddDays(30);

        foreach (var atividade in atividades)
        {
            var agenda = await agendaRepository.ObterPorIdAsync(atividade.AgendaId, cancellationToken);
            if (agenda is null)
            {
                continue;
            }

            var recorrencia = await recorrenciaRepository.ObterPorAtividadeAsync(
                atividade.Id,
                cancellationToken);
            var excecoes = await ocorrenciaRepository.ListarPorAtividadesAsync(
                new[] { atividade.Id },
                cancellationToken);
            var ocorrencias = AtividadeOcorrencias.GerarOcorrenciasNoPeriodo(
                atividade,
                recorrencia,
                excecoes,
                periodoInicio,
                periodoFim);

            foreach (var (original, inicio) in ocorrencias)
            {
                var excecao = excecoes.FirstOrDefault(registro =>
                    registro.DataInicioOriginal == original);
                var antecedencia = excecao?.AntecedenciaNotificacaoMinutos
                    ?? atividade.AntecedenciaNotificacaoMinutos;
                if (antecedencia is null)
                {
                    continue;
                }

                var disparo = inicio.AddMinutes(-antecedencia.Value);
                if (disparo > agora || inicio < agora - intervalo || inicio > agora.AddDays(30))
                {
                    continue;
                }

                var destinatarios = new HashSet<Guid> { agenda.UsuarioId };
                if (agenda.NotificarCompartilhados)
                {
                    var compartilhamentos = await compartilhamentoRepository.ListarPorAgendaAsync(
                        agenda.Id,
                        cancellationToken);
                    destinatarios.UnionWith(compartilhamentos
                        .Where(compartilhamento => compartilhamento.Ativo)
                        .Select(compartilhamento => compartilhamento.UsuarioId));
                }

                var assinaturas = await assinaturaRepository.ListarPorUsuariosAsync(
                    destinatarios,
                    cancellationToken);

                foreach (var assinatura in assinaturas)
                {
                    var jaEnviada = await notificacaoRepository.ExisteAsync(
                        assinatura.Id,
                        atividade.Id,
                        original,
                        inicio,
                        cancellationToken);
                    if (jaEnviada)
                    {
                        continue;
                    }

                    var payload = JsonSerializer.Serialize(new
                    {
                        title = "Lembrete de atividade",
                        body = $"{(excecao?.Titulo ?? atividade.Titulo)} está prestes a começar.",
                        startsAt = DateTime.SpecifyKind(inicio, DateTimeKind.Utc),
                        url = "/dashboard"
                    });

                    try
                    {
                        var resultadoEnvio = await sender.EnviarAsync(
                            assinatura,
                            payload,
                            cancellationToken);

                        if (resultadoEnvio == ResultadoEnvioPush.AssinaturaExpirada)
                        {
                            assinaturaRepository.Remover(assinatura);
                            await unitOfWork.SalvarAlteracoesAsync(cancellationToken);
                            assinaturasExpiradas++;
                            continue;
                        }

                        notificacaoRepository.Adicionar(
                            new NotificacaoPushEnviada(assinatura.Id, atividade.Id, original, inicio));
                        await unitOfWork.SalvarAlteracoesAsync(cancellationToken);
                        notificacoesEnviadas++;
                    }
                    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                    {
                        throw;
                    }
                    catch (Exception)
                    {
                        falhasEnvio++;
                    }
                }
            }
        }

        await notificacaoRepository.RemoverEnviadasAntesAsync(
            agora - RetencaoEntregas,
            cancellationToken);

        return new ResultadoProcessamentoNotificacoesPush(
            notificacoesEnviadas,
            assinaturasExpiradas,
            falhasEnvio,
            true);
    }
}
