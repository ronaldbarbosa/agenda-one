using MediatR;

namespace AgendaOne.Application.Features.Usuarios.Commands.AlterarSenha;

public sealed record AlterarSenhaCommand(
    string SenhaAtual,
    string NovaSenha) : IRequest<Unit>;
