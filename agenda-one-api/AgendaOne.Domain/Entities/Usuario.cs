using System.Net.Mail;
using AgendaOne.Domain.Common;

namespace AgendaOne.Domain.Entities;

public sealed class Usuario : EntidadeAtiva
{
    public string Nome { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;

    private Usuario()
    {
    }

    public Usuario(string nome, string email)
    {
        DefinirNome(nome);
        DefinirEmail(email);
    }

    public void AtualizarNome(string nome)
    {
        DefinirNome(nome);
        MarcarComoAtualizado();
    }

    public void AtualizarEmail(string email)
    {
        DefinirEmail(email);
        MarcarComoAtualizado();
    }

    private void DefinirNome(string nome)
    {
        if (string.IsNullOrWhiteSpace(nome))
        {
            throw new ArgumentException("O nome é obrigatório.", nameof(nome));
        }

        Nome = nome.Trim();
    }

    private void DefinirEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email) || !MailAddress.TryCreate(email, out _))
        {
            throw new ArgumentException("O email é obrigatório e deve estar em formato válido.", nameof(email));
        }

        Email = email.Trim();
    }
}
