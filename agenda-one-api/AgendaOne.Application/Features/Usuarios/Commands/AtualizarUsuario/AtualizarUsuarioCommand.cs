using AgendaOne.Application.DTOs;
using MediatR;

namespace AgendaOne.Application.Features.Usuarios.Commands.AtualizarUsuario;

public sealed record AtualizarUsuarioCommand(
    string Nome,
    string Email) : IRequest<UsuarioDto>;
