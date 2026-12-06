using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.Abstractions.Services;
using AgendaOne.Application.DTOs;
using AgendaOne.Domain.Entities;
using MediatR;

namespace AgendaOne.Application.Features.Usuarios.Commands.CriarUsuario;

public class CriarUsuarioCommandHandler(
    IAutenticacaoService autenticacaoService,
    IUsuarioRepository usuarioRepository) : IRequestHandler<CriarUsuarioCommand, UsuarioDto>
{
    public async Task<UsuarioDto> Handle(
        CriarUsuarioCommand request,
        CancellationToken cancellationToken)
    {
        var usuario = new Usuario(request.Nome, request.Email);
        usuarioRepository.Adicionar(usuario);

        await autenticacaoService.CriarCredencialAsync(usuario.Id, usuario.Email, request.Senha, cancellationToken);
        
        // atomicidade garantida pelo SaveChanges do UserManager 

        return usuario.ParaDto();
    }
}