using AgendaOne.Application.DTOs;
using MediatR;

namespace AgendaOne.Application.Features.Usuarios.Commands.AlterarAtivacaoUsuario;

public sealed record AlterarAtivacaoUsuarioCommand(bool Ativo) : IRequest<UsuarioDto>;
