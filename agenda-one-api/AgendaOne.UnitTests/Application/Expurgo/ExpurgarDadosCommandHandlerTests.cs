using AgendaOne.Application.Abstractions.Services;
using AgendaOne.Application.Features.Expurgo.Commands.ExpurgarDados;
using Moq;
using Xunit;

namespace AgendaOne.UnitTests.Application.Expurgo;

[Trait("RNF", "RNF05")]
[Trait("RegraNegocio", "RN-GER-02")]
public sealed class ExpurgarDadosCommandHandlerTests
{
    private static readonly DateTimeOffset Agora = new(2026, 12, 2, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Deve_expurgar_com_base_na_retencao_configurada()
    {
        var resultadoEsperado = new ResultadoExpurgo(1, 1, 2, 3, 4, 5);
        var expurgador = new Mock<IExpurgadorDados>();
        var limiteEsperado = Agora.UtcDateTime.AddDays(-90);

        expurgador
            .Setup(servico => servico.ExpurgarAsync(
                limiteEsperado,
                500,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(resultadoEsperado);

        var handler = new ExpurgarDadosCommandHandler(
            expurgador.Object,
            new TimeProviderFixo(Agora));

        var resultado = await handler.Handle(
            new ExpurgarDadosCommand(90, 500),
            CancellationToken.None);

        Assert.Equal(resultadoEsperado, resultado);
        expurgador.Verify(
            servico => servico.ExpurgarAsync(
                limiteEsperado,
                500,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Deve_propagar_cancelamento_para_o_expurgador()
    {
        var expurgador = new Mock<IExpurgadorDados>();
        using var cancellationTokenSource = new CancellationTokenSource();
        var cancelamento = cancellationTokenSource.Token;

        expurgador
            .Setup(servico => servico.ExpurgarAsync(
                It.IsAny<DateTime>(),
                It.IsAny<int>(),
                cancelamento))
            .ThrowsAsync(new OperationCanceledException(cancelamento));

        var handler = new ExpurgarDadosCommandHandler(
            expurgador.Object,
            new TimeProviderFixo(Agora));

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            handler.Handle(new ExpurgarDadosCommand(90, 500), cancelamento));
    }

    private sealed class TimeProviderFixo(DateTimeOffset agora) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => agora;
    }
}
