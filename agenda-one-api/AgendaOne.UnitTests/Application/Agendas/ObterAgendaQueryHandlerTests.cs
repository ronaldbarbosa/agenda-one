using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.Features.Agendas.Queries.ObterAgenda;
using AgendaOne.Domain.Entities;
using Moq;
using Xunit;

namespace AgendaOne.UnitTests.Application.Agendas;

[Trait("RF", "RF12")]
[Trait("RegraNegocio", "RN-AGE-02")]
public sealed class ObterAgendaQueryHandlerTests
{
    private readonly Mock<IAgendaRepository> _agendaRepository = new();
    private readonly Mock<IUsuarioAtual> _usuarioAtual = new();
    private readonly ObterAgendaQueryHandler _handler;

    public ObterAgendaQueryHandlerTests()
    {
        _handler = new ObterAgendaQueryHandler(
            _agendaRepository.Object,
            _usuarioAtual.Object);
    }

    [Fact]
    public async Task Deve_retornar_agenda_quando_usuario_possui_acesso()
    {
        var usuarioId = Guid.NewGuid();
        var agenda = CriarAgenda(usuarioId);

        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns(usuarioId);
        _agendaRepository
            .Setup(repositorio => repositorio.ObterPorIdAsync(agenda.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(agenda);
        _agendaRepository
            .Setup(repositorio => repositorio.PossuiAcessoAsync(
                agenda.Id,
                usuarioId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var resultado = await _handler.Handle(new ObterAgendaQuery(agenda.Id), CancellationToken.None);

        Assert.Equal(agenda.Id, resultado.Id);
        Assert.Equal(agenda.Titulo, resultado.Titulo);
    }

    [Fact]
    public async Task Deve_lancar_quando_agenda_nao_encontrada()
    {
        var agendaId = Guid.NewGuid();
        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns(Guid.NewGuid());
        _agendaRepository
            .Setup(repositorio => repositorio.ObterPorIdAsync(agendaId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Agenda?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            _handler.Handle(new ObterAgendaQuery(agendaId), CancellationToken.None));
    }

    [Fact]
    public async Task Deve_lancar_quando_usuario_nao_possui_acesso()
    {
        var agenda = CriarAgenda(Guid.NewGuid());
        var usuarioId = Guid.NewGuid();

        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns(usuarioId);
        _agendaRepository
            .Setup(repositorio => repositorio.ObterPorIdAsync(agenda.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(agenda);
        _agendaRepository
            .Setup(repositorio => repositorio.PossuiAcessoAsync(
                agenda.Id,
                usuarioId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            _handler.Handle(new ObterAgendaQuery(agenda.Id), CancellationToken.None));
    }

    private static Agenda CriarAgenda(Guid usuarioId) =>
        new(
            usuarioId,
            "Trabalho",
            null,
            false,
            TimeSpan.FromMinutes(30),
            TimeSpan.FromHours(2));
}
