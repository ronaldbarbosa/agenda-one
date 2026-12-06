using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Services;
using MediatR;

namespace AgendaOne.Application.Features.Usuarios.Commands.AlterarSenha;

public sealed class AlterarSenhaCommandHandler(
    IAutenticacaoService autenticacaoService,
    IUsuarioAtual usuarioAtual)
    : IRequestHandler<AlterarSenhaCommand, Unit>
{
    public async Task<Unit> Handle(
        AlterarSenhaCommand request,
        CancellationToken cancellationToken)
    {
        var usuarioId = usuarioAtual.UsuarioId
            ?? throw new UnauthorizedAccessException("Usuário não autenticado.");

        await autenticacaoService.AlterarSenhaAsync(
            usuarioId,
            request.SenhaAtual,
            request.NovaSenha,
            cancellationToken);

        return Unit.Value;
    }
}
