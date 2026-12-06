using AgendaOne.Application.Abstractions.Services;
using MediatR;

namespace AgendaOne.Application.Features.Expurgo.Commands.ExpurgarDados;

public sealed record ExpurgarDadosCommand(int RetencaoDias, int TamanhoLote)
    : IRequest<ResultadoExpurgo>;
