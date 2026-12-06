using System.Text;

namespace AgendaOne.Infrastructure.Identity;

public sealed class JwtOptions
{
    public const string Secao = "Jwt";

    public string Chave { get; set; } = string.Empty;
    public string Emissor { get; set; } = string.Empty;
    public string Audiencia { get; set; } = string.Empty;
    public int ExpiracaoEmMinutos { get; set; } = 60;
    public int ExpiracaoRenovacaoEmDias { get; set; } = 7;

    public void Validar()
    {
        if (string.IsNullOrWhiteSpace(Chave) || Encoding.UTF8.GetByteCount(Chave) < 32)
        {
            throw new InvalidOperationException(
                "A configuração 'Jwt:Chave' deve ter pelo menos 32 bytes.");
        }

        if (string.IsNullOrWhiteSpace(Emissor))
        {
            throw new InvalidOperationException("A configuração 'Jwt:Emissor' é obrigatória.");
        }

        if (string.IsNullOrWhiteSpace(Audiencia))
        {
            throw new InvalidOperationException("A configuração 'Jwt:Audiencia' é obrigatória.");
        }

        if (ExpiracaoEmMinutos <= 0)
        {
            throw new InvalidOperationException(
                "A configuração 'Jwt:ExpiracaoEmMinutos' deve ser positiva.");
        }

        if (ExpiracaoRenovacaoEmDias <= 0)
        {
            throw new InvalidOperationException(
                "A configuração 'Jwt:ExpiracaoRenovacaoEmDias' deve ser positiva.");
        }
    }
}
