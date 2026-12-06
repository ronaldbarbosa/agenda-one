using FluentValidation;

namespace AgendaOne.Application.Features.Usuarios.Commands.CriarUsuario;

public class CriarUsuarioCommandValidator : AbstractValidator<CriarUsuarioCommand>
{
    public CriarUsuarioCommandValidator()
    {
        RuleFor(command => command.Email)
            .NotEmpty().WithMessage("O email é obrigatório")
            .EmailAddress().WithMessage("Email inválido")
            .MaximumLength(256).WithMessage("O email deve ter no máximo 256 caracteres");

        RuleFor(command => command.Nome)
            .NotEmpty().WithMessage("O nome é obrigatório")
            .MaximumLength(150).WithMessage("O nome deve ter no máximo 150 caracteres");
        
        RuleFor(command => command.Senha)
            .NotEmpty().WithMessage("A senha é obrigatória");
    }
}