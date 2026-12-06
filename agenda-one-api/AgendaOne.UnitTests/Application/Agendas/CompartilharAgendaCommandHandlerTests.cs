using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.Exceptions;
using AgendaOne.Application.Features.Agendas.Commands.CompartilharAgenda;
using AgendaOne.Domain.Entities;
using Moq;
using Xunit;

namespace AgendaOne.UnitTests.Application.Agendas;

[Trait("RF", "RF15")]
[Trait("RegraNegocio", "RN-COM-01")]
public sealed class CompartilharAgendaCommandHandlerTests
{
    private const string EmailConvidado = "convidado@teste.com";

    private readonly Mock<IAgendaRepository> _agendaRepository = new();
    private readonly Mock<IUsuarioRepository> _usuarioRepository = new();
    private readonly Mock<IAgendaCompartilhamentoRepository> _compartilhamentoRepository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IUsuarioAtual> _usuarioAtual = new();
    private readonly CompartilharAgendaCommandHandler _handler;

    public CompartilharAgendaCommandHandlerTests()
    {
        _unitOfWork
            .Setup(unitOfWork => unitOfWork.SalvarAlteracoesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        _handler = new CompartilharAgendaCommandHandler(
            _agendaRepository.Object,
            _usuarioRepository.Object,
            _compartilhamentoRepository.Object,
            _unitOfWork.Object,
            _usuarioAtual.Object);
    }

    [Fact]
    public async Task Deve_criar_compartilhamento_para_convidado()
    {
        var donoId = Guid.NewGuid();
        var agenda = CriarAgendaParaAtualizacao(donoId);
        var convidado = new Usuario("Convidado", EmailConvidado);

        _usuarioRepository
            .Setup(repositorio => repositorio.ObterPorEmailAsync(
                EmailConvidado,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(convidado);
        _compartilhamentoRepository
            .Setup(repositorio => repositorio.ObterAsync(
                agenda.Id,
                convidado.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((AgendaCompartilhamento?)null);

        var resultado = await _handler.Handle(
            new CompartilharAgendaCommand(agenda.Id, EmailConvidado),
            CancellationToken.None);

        Assert.Equal(agenda.Id, resultado.AgendaId);
        Assert.Equal(convidado.Id, resultado.UsuarioId);
        Assert.True(resultado.Ativo);
        _compartilhamentoRepository.Verify(
            repositorio => repositorio.Adicionar(It.IsAny<AgendaCompartilhamento>()),
            Times.Once);
        _unitOfWork.Verify(
            unitOfWork => unitOfWork.SalvarAlteracoesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Deve_reativar_compartilhamento_inativo()
    {
        var donoId = Guid.NewGuid();
        var agenda = CriarAgendaParaAtualizacao(donoId);
        var convidado = new Usuario("Convidado", EmailConvidado);
        var compartilhamento = new AgendaCompartilhamento(agenda.Id, convidado.Id);
        compartilhamento.Inativar();

        _usuarioRepository
            .Setup(repositorio => repositorio.ObterPorEmailAsync(
                EmailConvidado,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(convidado);
        _compartilhamentoRepository
            .Setup(repositorio => repositorio.ObterAsync(
                agenda.Id,
                convidado.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(compartilhamento);

        var resultado = await _handler.Handle(
            new CompartilharAgendaCommand(agenda.Id, EmailConvidado),
            CancellationToken.None);

        Assert.True(resultado.Ativo);
        _compartilhamentoRepository.Verify(
            repositorio => repositorio.Adicionar(It.IsAny<AgendaCompartilhamento>()),
            Times.Never);
        _unitOfWork.Verify(
            unitOfWork => unitOfWork.SalvarAlteracoesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Deve_retornar_compartilhamento_ativo_sem_salvar()
    {
        var donoId = Guid.NewGuid();
        var agenda = CriarAgendaParaAtualizacao(donoId);
        var convidado = new Usuario("Convidado", EmailConvidado);
        var compartilhamento = new AgendaCompartilhamento(agenda.Id, convidado.Id);

        _usuarioRepository
            .Setup(repositorio => repositorio.ObterPorEmailAsync(
                EmailConvidado,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(convidado);
        _compartilhamentoRepository
            .Setup(repositorio => repositorio.ObterAsync(
                agenda.Id,
                convidado.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(compartilhamento);

        var resultado = await _handler.Handle(
            new CompartilharAgendaCommand(agenda.Id, EmailConvidado),
            CancellationToken.None);

        Assert.Equal(compartilhamento.Id, resultado.Id);
        Assert.True(resultado.Ativo);
        _unitOfWork.Verify(
            unitOfWork => unitOfWork.SalvarAlteracoesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Deve_lancar_quando_compartilhar_com_proprio_usuario()
    {
        var dono = new Usuario("Dono", EmailConvidado);
        var agenda = new Agenda(
            dono.Id,
            "Trabalho",
            null,
            false,
            TimeSpan.FromMinutes(30),
            TimeSpan.FromHours(2));

        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns(dono.Id);
        _agendaRepository
            .Setup(repositorio => repositorio.ObterParaAtualizacaoAsync(
                agenda.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(agenda);
        _usuarioRepository
            .Setup(repositorio => repositorio.ObterPorEmailAsync(
                EmailConvidado,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(dono);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _handler.Handle(
                new CompartilharAgendaCommand(agenda.Id, EmailConvidado),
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
                new CompartilharAgendaCommand(agenda.Id, EmailConvidado),
                CancellationToken.None));
    }

    [Fact]
    public async Task Deve_lancar_proibido_quando_usuario_nao_e_dono()
    {
        var agenda = CriarAgendaParaAtualizacao(Guid.NewGuid());
        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns(Guid.NewGuid());

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            _handler.Handle(
                new CompartilharAgendaCommand(agenda.Id, EmailConvidado),
                CancellationToken.None));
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
