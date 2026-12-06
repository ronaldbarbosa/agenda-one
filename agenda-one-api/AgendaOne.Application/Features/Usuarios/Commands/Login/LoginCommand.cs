using AgendaOne.Application.DTOs;
using MediatR;

namespace AgendaOne.Application.Features.Usuarios.Commands.Login;

public sealed record LoginCommand(
    string Email,
    string Senha) : IRequest<LoginResponseDto>;
