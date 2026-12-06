using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.Exceptions;
using AgendaOne.Application.Features.Atividades.Commands.CancelarAtividade;
using AgendaOne.Application.Features.Atividades.Commands.ConcluirAtividade;
using AgendaOne.Application.Features.Atividades.Commands.ConfirmarAtividade;
using AgendaOne.Domain.Entities;
using AgendaOne.Domain.Enums;
using Moq;
using Xunit;

namespace AgendaOne.UnitTests.Application.Atividades;

[Trait("RF", "RF04")]
[Trait("RegraNegocio", "RN-ATI-06")]
public sealed class AtividadeStatusCommandHandlerTests
{
    private readonly Mock<IAtividadeRepository> _atividadeRepository = new();
    private readonly Mock<IAgendaRepository> _agendaRepository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IUsuarioAtual> _usuarioAtual = new();

    public AtividadeStatusCommandHandlerTests()
    {
        _unitOfWork
            .Setup(unitOfWork => unitOfWork.SalvarAlteracoesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
    }

    [Fact]
    public async Task Deve_confirmar_atividade_agendada()
    {
        var (atividade, _) = ConfigurarAtividadeDoDono();
        var handler = CriarConfirmarHandler();

        var resultado = await handler.Handle(
            new ConfirmarAtividadeCommand(atividade.Id),
            CancellationToken.None);

        Assert.Equal(StatusAtividade.Confirmado, resultado.Status);
        Assert.Equal(StatusAtividade.Confirmado, atividade.Status);
    }

    [Fact]
    public async Task Deve_concluir_atividade_confirmada()
    {
        var (atividade, _) = ConfigurarAtividadeDoDono();
        atividade.Confirmar();
        var handler = CriarConcluirHandler();

        var resultado = await handler.Handle(
            new ConcluirAtividadeCommand(atividade.Id),
            CancellationToken.None);

        Assert.Equal(StatusAtividade.Concluido, resultado.Status);
        Assert.Equal(StatusAtividade.Concluido, atividade.Status);
    }

    [Fact]
    public async Task Deve_cancelar_atividade_agendada()
    {
        var (atividade, _) = ConfigurarAtividadeDoDono();
        var handler = CriarCancelarHandler();

        var resultado = await handler.Handle(
            new CancelarAtividadeCommand(atividade.Id),
            CancellationToken.None);

        Assert.Equal(StatusAtividade.Cancelado, resultado.Status);
        Assert.Equal(StatusAtividade.Cancelado, atividade.Status);
    }

    [Fact]
    public async Task Deve_lancar_quando_transicao_de_confirmacao_invalida()
    {
        var (atividade, _) = ConfigurarAtividadeDoDono();
        atividade.Confirmar();
        var handler = CriarConfirmarHandler();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.Handle(new ConfirmarAtividadeCommand(atividade.Id), CancellationToken.None));
    }

    [Fact]
    public async Task Deve_lancar_quando_transicao_de_conclusao_invalida()
    {
        var (atividade, _) = ConfigurarAtividadeDoDono();
        var handler = CriarConcluirHandler();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.Handle(new ConcluirAtividadeCommand(atividade.Id), CancellationToken.None));
    }

    [Fact]
    public async Task Deve_lancar_proibido_quando_usuario_nao_e_dono()
    {
        var (atividade, _) = ConfigurarAtividadeDoDono();
        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns(Guid.NewGuid());
        var handler = CriarConfirmarHandler();

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            handler.Handle(new ConfirmarAtividadeCommand(atividade.Id), CancellationToken.None));
    }

    [Fact]
    public async Task Deve_lancar_quando_agenda_inativa()
    {
        var (atividade, agenda) = ConfigurarAtividadeDoDono();
        agenda.Inativar();
        var handler = CriarConfirmarHandler();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.Handle(new ConfirmarAtividadeCommand(atividade.Id), CancellationToken.None));
    }

    [Fact]
    public async Task Deve_lancar_proibido_ao_concluir_quando_usuario_nao_e_dono()
    {
        var (atividade, _) = ConfigurarAtividadeDoDono();
        atividade.Confirmar();
        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns(Guid.NewGuid());
        var handler = CriarConcluirHandler();

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            handler.Handle(new ConcluirAtividadeCommand(atividade.Id), CancellationToken.None));
    }

    [Fact]
    public async Task Deve_lancar_quando_agenda_inativa_ao_concluir()
    {
        var (atividade, agenda) = ConfigurarAtividadeDoDono();
        atividade.Confirmar();
        agenda.Inativar();
        var handler = CriarConcluirHandler();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.Handle(new ConcluirAtividadeCommand(atividade.Id), CancellationToken.None));
    }

    [Fact]
    public async Task Deve_lancar_proibido_ao_cancelar_quando_usuario_nao_e_dono()
    {
        var (atividade, _) = ConfigurarAtividadeDoDono();
        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns(Guid.NewGuid());
        var handler = CriarCancelarHandler();

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            handler.Handle(new CancelarAtividadeCommand(atividade.Id), CancellationToken.None));
    }

    [Fact]
    public async Task Deve_lancar_quando_agenda_inativa_ao_cancelar()
    {
        var (atividade, agenda) = ConfigurarAtividadeDoDono();
        agenda.Inativar();
        var handler = CriarCancelarHandler();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.Handle(new CancelarAtividadeCommand(atividade.Id), CancellationToken.None));
    }

    private ConfirmarAtividadeCommandHandler CriarConfirmarHandler() =>
        new(
            _atividadeRepository.Object,
            _agendaRepository.Object,
            _unitOfWork.Object,
            _usuarioAtual.Object);

    private ConcluirAtividadeCommandHandler CriarConcluirHandler() =>
        new(
            _atividadeRepository.Object,
            _agendaRepository.Object,
            _unitOfWork.Object,
            _usuarioAtual.Object);

    private CancelarAtividadeCommandHandler CriarCancelarHandler() =>
        new(
            _atividadeRepository.Object,
            _agendaRepository.Object,
            _unitOfWork.Object,
            _usuarioAtual.Object);

    private (Atividade Atividade, Agenda Agenda) ConfigurarAtividadeDoDono()
    {
        var agenda = AtividadeFactory.CriarAgenda(Guid.NewGuid());
        var atividade = AtividadeFactory.CriarAtividade(agenda.Id);

        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns(agenda.UsuarioId);
        _atividadeRepository
            .Setup(repositorio => repositorio.ObterParaAtualizacaoAsync(
                atividade.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(atividade);
        _agendaRepository
            .Setup(repositorio => repositorio.ObterPorIdAsync(
                agenda.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(agenda);

        return (atividade, agenda);
    }
}
