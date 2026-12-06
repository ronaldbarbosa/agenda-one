namespace AgendaOne.Domain.Entities;

public sealed class AssinaturaPush
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid UsuarioId { get; private set; }
    public string Endpoint { get; private set; } = string.Empty;
    public string ChavePublica { get; private set; } = string.Empty;
    public string ChaveAutenticacao { get; private set; } = string.Empty;
    public DateTime CriadoEm { get; private set; } = DateTime.UtcNow;
    public DateTime? AtualizadoEm { get; private set; }

    private AssinaturaPush()
    {
    }

    public AssinaturaPush(Guid usuarioId, string endpoint, string chavePublica, string chaveAutenticacao)
    {
        Atualizar(usuarioId, endpoint, chavePublica, chaveAutenticacao);
    }

    public void Atualizar(Guid usuarioId, string endpoint, string chavePublica, string chaveAutenticacao)
    {
        if (usuarioId == Guid.Empty) throw new ArgumentException("O usuário é obrigatório.", nameof(usuarioId));
        if (string.IsNullOrWhiteSpace(endpoint)) throw new ArgumentException("O endpoint é obrigatório.", nameof(endpoint));
        if (string.IsNullOrWhiteSpace(chavePublica)) throw new ArgumentException("A chave pública é obrigatória.", nameof(chavePublica));
        if (string.IsNullOrWhiteSpace(chaveAutenticacao)) throw new ArgumentException("A chave de autenticação é obrigatória.", nameof(chaveAutenticacao));

        UsuarioId = usuarioId;
        Endpoint = endpoint;
        ChavePublica = chavePublica;
        ChaveAutenticacao = chaveAutenticacao;
        AtualizadoEm = DateTime.UtcNow;
    }
}
