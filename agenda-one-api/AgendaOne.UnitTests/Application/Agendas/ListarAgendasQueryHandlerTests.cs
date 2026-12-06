using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.Features.Agendas.Queries.ListarAgendas;
using AgendaOne.Domain.Entities;
using Moq;
using Xunit;

namespace AgendaOne.UnitTests.Application.Agendas;

[Trait("RF", "RF11")]
public sealed class ListarAgendasQueryHandlerTests
{
    private readonly Mock<IAgendaRepository> _agendaRepository = new();
    private readonly Mock<IUsuarioAtual> _usuarioAtual = new();
    private readonly ListarAgendasQueryHandler _handler;

    public ListarAgendasQueryHandlerTests()
    {
        _handler = new ListarAgendasQueryHandler(
            _agendaRepository.Object,
            _usuarioAtual.Object);
    }

    [Fact]
    public async Task Deve_listar_agendas_paginadas_do_usuario_autenticado()
    {
        var usuarioId = Guid.NewGuid();
        var agenda = new Agenda(
            usuarioId,
            "Trabalho",
            null,
            false,
            TimeSpan.FromMinutes(30),
            TimeSpan.FromHours(2));

        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns(usuarioId);
        _agendaRepository
            .Setup(repositorio => repositorio.ListarAsync(
                usuarioId,
                "Trab",
                true,
                2,
                5,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((new[] { agenda }, 6));

        var resultado = await _handler.Handle(
            new ListarAgendasQuery("Trab", true, 2, 5),
            CancellationToken.None);

        Assert.Single(resultado.Itens);
        Assert.Equal(agenda.Id, resultado.Itens[0].Id);
        Assert.Equal(2, resultado.Pagina);
        Assert.Equal(5, resultado.TamanhoPagina);
        Assert.Equal(6, resultado.Total);
        Assert.Equal(2, resultado.TotalPaginas);
    }

    [Fact]
    public async Task Deve_lancar_nao_autorizado_quando_usuario_nao_autenticado()
    {
        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns((Guid?)null);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _handler.Handle(new ListarAgendasQuery(null, null), CancellationToken.None));

        _agendaRepository.Verify(
            repositorio => repositorio.ListarAsync(
                It.IsAny<Guid>(),
                It.IsAny<string?>(),
                It.IsAny<bool?>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
