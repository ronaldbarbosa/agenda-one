using AgendaOne.Application.Features.Atividades.Queries.ListarAtividades;
using Xunit;

namespace AgendaOne.UnitTests.Application.Atividades;

[Trait("RF", "RF02")]
public sealed class ListarAtividadesQueryValidatorTests
{
    private readonly ListarAtividadesQueryValidator _validator = new();

    [Fact]
    public void Deve_aceitar_query_valida()
    {
        var resultado = _validator.Validate(CriarQuery());

        Assert.True(resultado.IsValid);
    }

    [Fact]
    public void Deve_rejeitar_agenda_vazia()
    {
        var resultado = _validator.Validate(CriarQuery() with { AgendaId = Guid.Empty });

        Assert.Contains(resultado.Errors, erro => erro.PropertyName == nameof(ListarAtividadesQuery.AgendaId));
    }

    [Fact]
    public void Deve_rejeitar_periodo_incompleto()
    {
        var resultado = _validator.Validate(CriarQuery() with
        {
            DataInicio = DateTime.UtcNow,
            DataFim = null
        });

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

    [Fact]
    public void Deve_rejeitar_paginacao_invalida()
    {
        var resultado = _validator.Validate(CriarQuery() with { Pagina = 0, TamanhoPagina = 101 });

        Assert.Contains(resultado.Errors, erro => erro.PropertyName == nameof(ListarAtividadesQuery.Pagina));
        Assert.Contains(resultado.Errors, erro => erro.PropertyName == nameof(ListarAtividadesQuery.TamanhoPagina));
    }

    private static ListarAtividadesQuery CriarQuery() =>
        new(Guid.NewGuid(), null, null, null, null);
}
