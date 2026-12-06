using AgendaOne.Application.Features.Recorrencias.Commands.AtualizarRecorrencia;
using AgendaOne.Application.Features.Recorrencias.Commands.CriarRecorrencia;
using AgendaOne.Domain.Enums;
using Xunit;

namespace AgendaOne.UnitTests.Application.Recorrencias;

[Trait("RF", "RF17")]
public sealed class RecorrenciaCommandValidatorTests
{
    [Fact]
    public void Deve_aceitar_comando_de_criacao_valido()
    {
        var resultado = new CriarRecorrenciaCommandValidator().Validate(
            new CriarRecorrenciaCommand(
                Guid.NewGuid(),
                TipoRecorrencia.Semanal,
                DateTime.UtcNow.AddDays(7)));

        Assert.True(resultado.IsValid);
    }

    [Fact]
    public void Deve_rejeitar_criacao_sem_atividade()
    {
        var resultado = new CriarRecorrenciaCommandValidator().Validate(
            new CriarRecorrenciaCommand(
                Guid.Empty,
                TipoRecorrencia.Semanal,
                DateTime.UtcNow.AddDays(7)));

        Assert.Contains(
            resultado.Errors,
            erro => erro.PropertyName == nameof(CriarRecorrenciaCommand.AtividadeId));
    }

    [Fact]
    public void Deve_rejeitar_criacao_sem_data_fim()
    {
        var resultado = new CriarRecorrenciaCommandValidator().Validate(
            new CriarRecorrenciaCommand(Guid.NewGuid(), TipoRecorrencia.Diaria, default));

        Assert.Contains(
            resultado.Errors,
            erro => erro.PropertyName == nameof(CriarRecorrenciaCommand.DataFim));
    }

    [Fact]
    public void Deve_rejeitar_atualizacao_com_tipo_invalido()
    {
        var resultado = new AtualizarRecorrenciaCommandValidator().Validate(
            new AtualizarRecorrenciaCommand(
                Guid.NewGuid(),
                (TipoRecorrencia)99,
                DateTime.UtcNow.AddDays(7)));

        Assert.Contains(
            resultado.Errors,
            erro => erro.PropertyName == nameof(AtualizarRecorrenciaCommand.TipoRecorrencia));
    }
}
