using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.Exceptions;
using AgendaOne.Application.Features.Agendas.Queries.ListarCompartilhamentosAgenda;
using AgendaOne.Domain.Entities;
using Moq;
using Xunit;

namespace AgendaOne.UnitTests.Application.Agendas;

[Trait("RF", "RF15")]
public sealed class ListarCompartilhamentosAgendaQueryHandlerTests
{
    private readonly Mock<IAgendaRepository> _agendaRepository = new();
    private readonly Mock<IAgendaCompartilhamentoRepository> _compartilhamentoRepository = new();
    private readonly Mock<IUsuarioRepository> _usuarioRepository = new();
    private readonly Mock<IUsuarioAtual> _usuarioAtual = new();
    private readonly ListarCompartilhamentosAgendaQueryHandler _handler;

    public ListarCompartilhamentosAgendaQueryHandlerTests()
    {
        _handler = new ListarCompartilhamentosAgendaQueryHandler(
            _agendaRepository.Object,
            _compartilhamentoRepository.Object,
            _usuarioRepository.Object,
            _usuarioAtual.Object);
    }

    [Fact]
    public async Task Deve_listar_compartilhamentos_com_email_do_convidado()
    {
        var (agenda, convidado) = ConfigurarAgendaDoDono();
        var compartilhamento = new AgendaCompartilhamento(agenda.Id, convidado.Id);
        _compartilhamentoRepository
            .Setup(repositorio => repositorio.ListarPorAgendaAsync(
                agenda.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { compartilhamento });
        _usuarioRepository
            .Setup(repositorio => repositorio.ObterPorIdAsync(
                convidado.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(convidado);

        var resultado = await _handler.Handle(
            new ListarCompartilhamentosAgendaQuery(agenda.Id),
            CancellationToken.None);

        var item = Assert.Single(resultado);
        Assert.Equal(compartilhamento.Id, item.Id);
        Assert.Equal(convidado.Email, item.Email);
        Assert.True(item.Ativo);
    }

    [Fact]
    public async Task Deve_ignorar_compartilhamento_de_usuario_inexistente()
    {
        var (agenda, convidado) = ConfigurarAgendaDoDono();
        var compartilhamento = new AgendaCompartilhamento(agenda.Id, convidado.Id);
        _compartilhamentoRepository
            .Setup(repositorio => repositorio.ListarPorAgendaAsync(
                agenda.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { compartilhamento });
        _usuarioRepository
            .Setup(repositorio => repositorio.ObterPorIdAsync(
                convidado.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Usuario?)null);

        var resultado = await _handler.Handle(
            new ListarCompartilhamentosAgendaQuery(agenda.Id),
            CancellationToken.None);

        Assert.Empty(resultado);
    }

    [Fact]
    public async Task Deve_lancar_nao_autorizado_quando_usuario_nao_autenticado()
    {
        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns((Guid?)null);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _handler.Handle(new ListarCompartilhamentosAgendaQuery(Guid.NewGuid()), CancellationToken.None));
    }

    [Fact]
    public async Task Deve_lancar_quando_agenda_nao_encontrada()
    {
        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns(Guid.NewGuid());
        _agendaRepository
            .Setup(repositorio => repositorio.ObterPorIdAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Agenda?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            _handler.Handle(new ListarCompartilhamentosAgendaQuery(Guid.NewGuid()), CancellationToken.None));
    }

    [Fact]
    public async Task Deve_lancar_proibido_quando_usuario_nao_e_dono()
    {
        var (agenda, _) = ConfigurarAgendaDoDono();
        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns(Guid.NewGuid());

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            _handler.Handle(new ListarCompartilhamentosAgendaQuery(agenda.Id), CancellationToken.None));
    }

    private (Agenda Agenda, Usuario Convidado) ConfigurarAgendaDoDono()
    {
        var donoId = Guid.NewGuid();
        var agenda = new Agenda(
            donoId,
            "Trabalho",
            null,
            false,
            TimeSpan.FromMinutes(30),
            TimeSpan.FromHours(2));
        var convidado = new Usuario("Convidado", "convidado@teste.com");

        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns(donoId);
        _agendaRepository
            .Setup(repositorio => repositorio.ObterPorIdAsync(
                agenda.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(agenda);

        return (agenda, convidado);
    }
}
