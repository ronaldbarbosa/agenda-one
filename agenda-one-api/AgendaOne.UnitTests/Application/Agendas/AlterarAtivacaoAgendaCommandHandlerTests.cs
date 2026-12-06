using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.Exceptions;
using AgendaOne.Application.Features.Agendas.Commands.AlterarAtivacaoAgenda;
using AgendaOne.Domain.Entities;
using Moq;
using Xunit;

namespace AgendaOne.UnitTests.Application.Agendas;

[Trait("RegraNegocio", "RN-AGE-05")]
[Trait("RegraNegocio", "RN-GER-01")]
public sealed class AlterarAtivacaoAgendaCommandHandlerTests
{
    private readonly Mock<IAgendaRepository> _agendaRepository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IUsuarioAtual> _usuarioAtual = new();
    private readonly AlterarAtivacaoAgendaCommandHandler _handler;

    public AlterarAtivacaoAgendaCommandHandlerTests()
    {
        _unitOfWork
            .Setup(unitOfWork => unitOfWork.SalvarAlteracoesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        _handler = new AlterarAtivacaoAgendaCommandHandler(
            _agendaRepository.Object,
            _unitOfWork.Object,
            _usuarioAtual.Object);
    }

    [Fact]
    public async Task Deve_inativar_agenda_do_dono()
    {
        var usuarioId = Guid.NewGuid();
        var agenda = CriarAgendaParaAtualizacao(usuarioId);

        var resultado = await _handler.Handle(
            new AlterarAtivacaoAgendaCommand(agenda.Id, false),
            CancellationToken.None);

        Assert.False(agenda.Ativo);
        Assert.False(resultado.Ativo);
        _unitOfWork.Verify(
            unitOfWork => unitOfWork.SalvarAlteracoesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Deve_reativar_agenda_do_dono()
    {
        var usuarioId = Guid.NewGuid();
        var agenda = CriarAgendaParaAtualizacao(usuarioId);
        agenda.Inativar();

        var resultado = await _handler.Handle(
            new AlterarAtivacaoAgendaCommand(agenda.Id, true),
            CancellationToken.None);

        Assert.True(agenda.Ativo);
        Assert.True(resultado.Ativo);
    }

    [Fact]
    public async Task Deve_lancar_proibido_quando_usuario_nao_e_dono()
    {
        var agenda = CriarAgendaParaAtualizacao(Guid.NewGuid());
        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns(Guid.NewGuid());

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            _handler.Handle(
                new AlterarAtivacaoAgendaCommand(agenda.Id, false),
                CancellationToken.None));

        Assert.True(agenda.Ativo);
    }

    private Agenda CriarAgendaParaAtualizacao(Guid usuarioId)
    {
        var agenda = new Agenda(
            usuarioId,
            "Trabalho",
            null,
            false,
            TimeSpan.FromMinutes(30),
            TimeSpan.FromHours(2));

        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns(usuarioId);
        _agendaRepository
            .Setup(repositorio => repositorio.ObterParaAtualizacaoAsync(
                agenda.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(agenda);

        return agenda;
    }
}
