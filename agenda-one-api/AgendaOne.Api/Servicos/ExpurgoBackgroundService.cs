using AgendaOne.Application.Features.Expurgo.Commands.ExpurgarDados;
using System.Diagnostics;
using MediatR;
using Microsoft.Extensions.Options;

namespace AgendaOne.Api.Servicos;

public sealed class ExpurgoBackgroundService(
    IServiceScopeFactory scopeFactory,
    IOptions<ExpurgoOptions> options,
    ILogger<ExpurgoBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(options.Value.IntervaloHoras));

        try
        {
            if (options.Value.ExecutarAoIniciar)
            {
                await ExecutarExpurgoAsync(stoppingToken);
            }

            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await ExecutarExpurgoAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }

    private async Task ExecutarExpurgoAsync(CancellationToken cancellationToken)
    {
        var cronometro = Stopwatch.StartNew();
        try
        {
            using var escopo = scopeFactory.CreateScope();
            var sender = escopo.ServiceProvider.GetRequiredService<ISender>();

            var resultado = await sender.Send(
                new ExpurgarDadosCommand(
                    options.Value.RetencaoDias,
                    options.Value.TamanhoLote),
                cancellationToken);

            logger.LogInformation(
                "Expurgo concluído: {Usuarios} usuários, {Credenciais} credenciais, {Agendas} agendas, {Atividades} atividades, {Recorrencias} recorrências e {Compartilhamentos} compartilhamentos.",
                resultado.Usuarios,
                resultado.Credenciais,
                resultado.Agendas,
                resultado.Atividades,
                resultado.Recorrencias,
                resultado.Compartilhamentos);
            logger.LogInformation(
                "Duração do expurgo: {DuracaoMs} ms. Retenção: {RetencaoDias} dias; tamanho do lote: {TamanhoLote}.",
                cronometro.ElapsedMilliseconds,
                options.Value.RetencaoDias,
                options.Value.TamanhoLote);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception excecao)
        {
            logger.LogError(excecao, "Falha ao executar o expurgo de dados.");
        }
    }
}
