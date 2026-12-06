using AgendaOne.Application.DTOs;
using MediatR;

namespace AgendaOne.Application.Features.Usuarios.Queries.ObterPerfil;

public sealed record ObterPerfilQuery : IRequest<UsuarioDto>;
