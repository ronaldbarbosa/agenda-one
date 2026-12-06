using AgendaOne.Application.DTOs;
using MediatR;

namespace AgendaOne.Application.Features.Usuarios.Commands.CriarUsuario;

public sealed record CriarUsuarioCommand(
    string Nome,
    string Email,
    string Senha) : IRequest<UsuarioDto>;