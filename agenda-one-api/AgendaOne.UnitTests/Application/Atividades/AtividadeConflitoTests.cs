using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.Common;
using AgendaOne.Domain.Entities;
using Moq;
using Xunit;

namespace AgendaOne.UnitTests.Application.Atividades;

[Trait("RegraNegocio", "RN-CON-01")]
public sealed class AtividadeConflitoTests
{
    private readonly Mock<IAtividadeRepository> _atividadeRepository = new();
    private readonly Mock<IRecorrenciaAtividadeRepository> _recorrenciaRepository = new();
    private readonly Mock<IAtividadeOcorrenciaRepository> _ocorrenciaRepository = new();

    [Fact]
    public async Task Deve_retornar_falso_quando_repositorio_nao_retorna_atividades()
    {
        _atividadeRepository
            .Setup(repositorio => repositorio.ListarParaConflitoAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyList<Atividade>)null!);

        var existe = await AtividadeConflito.ExisteAsync(
            _atividadeRepository.Object,
            _recorrenciaRepository.Object,
            _ocorrenciaRepository.Object,
            Guid.NewGuid(),
            [new IntervaloOcorrencia(DateTime.UtcNow, DateTime.UtcNow.AddHours(1))],
            null,
            CancellationToken.None);

        Assert.False(existe);
    }

    [Fact]
    public async Task Deve_tratar_recorrencias_nulas_ao_verificar_conflito()
    {
        var agendaId = Guid.NewGuid();
        var inicio = new DateTime(2025, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var outra = AtividadeFactory.CriarAtividade(
            agendaId,
            inicio.AddDays(1),
            inicio.AddDays(1).AddHours(1));

        _atividadeRepository
            .Setup(repositorio => repositorio.ListarParaConflitoAsync(
                agendaId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { outra });
        _recorrenciaRepository
            .Setup(repositorio => repositorio.ListarPorAtividadesAsync(
                It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyList<RecorrenciaAtividade>)null!);
        _ocorrenciaRepository
            .Setup(repositorio => repositorio.ListarPorAtividadesAsync(
                It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<AtividadeOcorrencia>());

        var existe = await AtividadeConflito.ExisteAsync(
            _atividadeRepository.Object,
            _recorrenciaRepository.Object,
            _ocorrenciaRepository.Object,
            agendaId,
            [new IntervaloOcorrencia(inicio, inicio.AddHours(1))],
            null,
            CancellationToken.None);

        Assert.False(existe);
    }

    [Fact]
    public async Task Deve_detectar_conflito_com_ocorrencia_personalizada()
    {
        var agendaId = Guid.NewGuid();
        var inicio = new DateTime(2025, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var outra = AtividadeFactory.CriarAtividade(
            agendaId,
            inicio.AddDays(1),
            inicio.AddDays(1).AddHours(1));
        var excecao = new AtividadeOcorrencia(outra.Id, outra.DataInicio);
        excecao.Atualizar(
            "Reunião",
            null,
            inicio.AddMinutes(30),
            inicio.AddMinutes(90),
            false,
            null);

        _atividadeRepository
            .Setup(repositorio => repositorio.ListarParaConflitoAsync(
                agendaId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { outra });
        _ocorrenciaRepository
            .Setup(repositorio => repositorio.ListarPorAtividadesAsync(
                It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { excecao });

        var existe = await AtividadeConflito.ExisteAsync(
            _atividadeRepository.Object,
            _recorrenciaRepository.Object,
            _ocorrenciaRepository.Object,
            agendaId,
            [new IntervaloOcorrencia(inicio, inicio.AddHours(1))],
            null,
            CancellationToken.None);

        Assert.True(existe);
    }
}
