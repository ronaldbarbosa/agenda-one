using AgendaOne.Application.DTOs;

namespace AgendaOne.Application.Abstractions.Services;

public interface ITokenService
{
    TokenAcessoDto GerarToken(Guid usuarioId, string email);
    Guid? ValidarTokenRenovacao(string tokenRenovacao);
}
