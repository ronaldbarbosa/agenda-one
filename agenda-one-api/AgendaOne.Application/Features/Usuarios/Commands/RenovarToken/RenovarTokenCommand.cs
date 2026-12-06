using AgendaOne.Application.DTOs;
using MediatR;

namespace AgendaOne.Application.Features.Usuarios.Commands.RenovarToken;

public sealed record RenovarTokenCommand(string TokenRenovacao) : IRequest<LoginResponseDto>;
