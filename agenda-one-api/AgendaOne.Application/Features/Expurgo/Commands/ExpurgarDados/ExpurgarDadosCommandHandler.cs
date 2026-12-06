using AgendaOne.Application.Abstractions.Services;
using MediatR;

namespace AgendaOne.Application.Features.Expurgo.Commands.ExpurgarDados;

public sealed class ExpurgarDadosCommandHandler(
    IExpurgadorDados expurgadorDados,
    TimeProvider timeProvider)
    : IRequestHandler<ExpurgarDadosCommand, ResultadoExpurgo>
{
    public Task<ResultadoExpurgo> Handle(
        ExpurgarDadosCommand request,
        CancellationToken cancellationToken)
    {
        var limite = timeProvider.GetUtcNow().UtcDateTime.AddDays(-request.RetencaoDias);

        return expurgadorDados.ExpurgarAsync(limite, request.TamanhoLote, cancellationToken);
    }
}
