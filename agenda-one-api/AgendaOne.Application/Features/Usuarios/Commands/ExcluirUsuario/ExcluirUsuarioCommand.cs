using MediatR;

namespace AgendaOne.Application.Features.Usuarios.Commands.ExcluirUsuario;

public sealed record ExcluirUsuarioCommand : IRequest<Unit>;
