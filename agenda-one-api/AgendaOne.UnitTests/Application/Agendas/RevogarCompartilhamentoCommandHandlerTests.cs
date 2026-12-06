using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.Exceptions;
using AgendaOne.Application.Features.Agendas.Commands.RevogarCompartilhamento;
using AgendaOne.Domain.Entities;
using Moq;
using Xunit;

namespace AgendaOne.UnitTests.Application.Agendas;

[Trait("RF", "RF16")]
[Trait("RegraNegocio", "RN-COM-04")]
public sealed class RevogarCompartilhamentoCommandHandlerTests
{
    private const string EmailConvidado = "convidado@teste.com";

    private readonly Mock<IAgendaRepository> _agendaRepository = new();
    private readonly Mock<IUsuarioRepository> _usuarioRepository = new();
    private readonly Mock<IAgendaCompartilhamentoRepository> _compartilhamentoRepository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IUsuarioAtual> _usuarioAtual = new();
    private readonly RevogarCompartilhamentoCommandHandler _handler;

    public RevogarCompartilhamentoCommandHandlerTests()
    {
        _unitOfWork
            .Setup(unitOfWork => unitOfWork.SalvarAlteracoesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        _handler = new RevogarCompartilhamentoCommandHandler(
            _agendaRepository.Object,
            _usuarioRepository.Object,
            _compartilhamentoRepository.Object,
            _unitOfWork.Object,
            _usuarioAtual.Object);
    }

    [Fact]
    public async Task Deve_revogar_compartilhamento_ativo()
    {
        var donoId = Guid.NewGuid();
        var agenda = CriarAgendaParaAtualizacao(donoId);
        var convidado = new Usuario("Convidado", EmailConvidado);
        var compartilhamento = new AgendaCompartilhamento(agenda.Id, convidado.Id);

        ConfigurarConvidado(convidado, compartilhamento);

        await _handler.Handle(
            new RevogarCompartilhamentoCommand(agenda.Id, EmailConvidado),
            CancellationToken.None);

        Assert.False(compartilhamento.Ativo);
        _unitOfWork.Verify(
            unitOfWork => unitOfWork.SalvarAlteracoesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Deve_lancar_quando_compartilhamento_nao_encontrado()
    {
        var donoId = Guid.NewGuid();
        var agenda = CriarAgendaParaAtualizacao(donoId);
        var convidado = new Usuario("Convidado", EmailConvidado);

        ConfigurarConvidado(convidado, null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            _handler.Handle(
                new RevogarCompartilhamentoCommand(agenda.Id, EmailConvidado),
                CancellationToken.None));
    }

    [Fact]
    public async Task Deve_lancar_quando_agenda_inativa()
    {
        var donoId = Guid.NewGuid();
        var agenda = CriarAgendaParaAtualizacao(donoId);
        agenda.Inativar();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _handler.Handle(
                new RevogarCompartilhamentoCommand(agenda.Id, EmailConvidado),
                CancellationToken.None));
    }

    [Fact]
    public async Task Deve_lancar_proibido_quando_usuario_nao_e_dono()
    {
        var agenda = CriarAgendaParaAtualizacao(Guid.NewGuid());
        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns(Guid.NewGuid());

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            _handler.Handle(
                new RevogarCompartilhamentoCommand(agenda.Id, EmailConvidado),
                CancellationToken.None));
    }

    private void ConfigurarConvidado(
        Usuario convidado,
        AgendaCompartilhamento? compartilhamento)
    {
        _usuarioRepository
            .Setup(repositorio => repositorio.ObterPorEmailAsync(
                EmailConvidado,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(convidado);
        _compartilhamentoRepository
            .Setup(repositorio => repositorio.ObterAsync(
                It.IsAny<Guid>(),
                convidado.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(compartilhamento);
    }

    private Agenda CriarAgendaParaAtualizacao(Guid donoId)
    {
        var agenda = new Agenda(
            donoId,
            "Trabalho",
            null,
            false,
            TimeSpan.FromMinutes(30),
            TimeSpan.FromHours(2));

        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns(donoId);
        _agendaRepository
            .Setup(repositorio => repositorio.ObterParaAtualizacaoAsync(
                agenda.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(agenda);

        return agenda;
    }
}
