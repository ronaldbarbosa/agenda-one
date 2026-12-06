using AgendaOne.Application.Features.Atividades.Queries.ObterAtividade;
using Xunit;

namespace AgendaOne.UnitTests.Application.Atividades;

[Trait("RF", "RF03")]
public sealed class ObterAtividadeQueryValidatorTests
{
    private readonly ObterAtividadeQueryValidator _validator = new();

    [Fact]
    public void Deve_aceitar_query_valida()
    {
        var resultado = _validator.Validate(CriarQuery());

        Assert.True(resultado.IsValid);
    }

    [Fact]
    public void Deve_rejeitar_atividade_vazia()
    {
        var resultado = _validator.Validate(CriarQuery() with { Id = Guid.Empty });

        Assert.Contains(resultado.Errors, erro => erro.PropertyName == nameof(ObterAtividadeQuery.Id));
    }

    [Fact]
    public void Deve_rejeitar_periodo_incompleto()
    {
        var resultado = _validator.Validate(CriarQuery() with { DataInicio = DateTime.UtcNow });

        Assert.Contains(
            resultado.Errors,
            erro => erro.ErrorMessage.Contains("Informe a data de início e a data de fim juntas."));
    }

    [Fact]
    public void Deve_rejeitar_periodo_invertido()
    {
        var resultado = _validator.Validate(CriarQuery() with
        {
            DataInicio = DateTime.UtcNow,
            DataFim = DateTime.UtcNow.AddDays(-1)
        });

        Assert.Contains(
            resultado.Errors,
            erro => erro.ErrorMessage.Contains("A data de fim do período deve ser maior ou igual à data de início."));
    }

    private static ObterAtividadeQuery CriarQuery() => new(Guid.NewGuid());
}
