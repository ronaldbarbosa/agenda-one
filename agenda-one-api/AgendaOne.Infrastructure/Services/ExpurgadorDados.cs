using AgendaOne.Application.Abstractions.Services;
using AgendaOne.Domain.Common;
using AgendaOne.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AgendaOne.Infrastructure.Services;

public sealed class ExpurgadorDados(AppDbContext contexto) : IExpurgadorDados
{
    private const string ChaveBloqueio = "agendaone-expurgo";

    public async Task<ResultadoExpurgo> ExpurgarAsync(
        DateTime limite,
        int tamanhoLote,
        CancellationToken cancellationToken = default)
    {
        if (limite == default)
        {
            throw new ArgumentException("O limite do expurgo é obrigatório.", nameof(limite));
        }

        if (tamanhoLote <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(tamanhoLote),
                "O tamanho do lote deve ser maior que zero.");
        }

        await using var transacao = await contexto.Database.BeginTransactionAsync(cancellationToken);

        await contexto.Database.ExecuteSqlRawAsync(
            "SELECT pg_advisory_xact_lock(hashtext({0}))",
            new object[] { ChaveBloqueio },
            cancellationToken);

        var contagem = await ExpurgarUsuariosExpiradosAsync(limite, tamanhoLote, cancellationToken);
        contagem += await ExpurgarAgendasExpiradasAsync(limite, tamanhoLote, cancellationToken);
        contagem += await ExpurgarAtividadesExpiradasAsync(limite, tamanhoLote, cancellationToken);

        var recorrencias = await ExpurgarEmLotesAsync(
            contexto.RecorrenciaAtividades.Where(recorrencia =>
                recorrencia.FoiExcluido &&
                recorrencia.ExcluidoEm != null &&
                recorrencia.ExcluidoEm <= limite),
            tamanhoLote,
            cancellationToken);

        var compartilhamentos = await ExpurgarEmLotesAsync(
            contexto.AgendaCompartilhamentos.Where(compartilhamento =>
                compartilhamento.FoiExcluido &&
                compartilhamento.ExcluidoEm != null &&
                compartilhamento.ExcluidoEm <= limite),
            tamanhoLote,
            cancellationToken);

        contagem += new ContagemExpurgo(
            Recorrencias: recorrencias,
            Compartilhamentos: compartilhamentos);

        await transacao.CommitAsync(cancellationToken);

        return new ResultadoExpurgo(
            contagem.Usuarios,
            contagem.Credenciais,
            contagem.Agendas,
            contagem.Atividades,
            contagem.Recorrencias,
            contagem.Compartilhamentos);
    }

    private async Task<ContagemExpurgo> ExpurgarUsuariosExpiradosAsync(
        DateTime limite,
        int tamanhoLote,
        CancellationToken cancellationToken)
    {
        var total = new ContagemExpurgo();

        while (true)
        {
            var usuariosIds = await contexto.Usuarios
                .Where(usuario =>
                    usuario.FoiExcluido &&
                    usuario.ExcluidoEm != null &&
                    usuario.ExcluidoEm <= limite)
                .OrderBy(usuario => usuario.ExcluidoEm)
                .Select(usuario => usuario.Id)
                .Take(tamanhoLote)
                .ToListAsync(cancellationToken);

            if (usuariosIds.Count == 0)
            {
                break;
            }

            total += await ExpurgarDadosDosUsuariosAsync(usuariosIds, cancellationToken);
        }

        return total;
    }

    private async Task<ContagemExpurgo> ExpurgarDadosDosUsuariosAsync(
        IReadOnlyCollection<Guid> usuariosIds,
        CancellationToken cancellationToken)
    {
        var agendas = contexto.Agendas
            .Where(agenda => usuariosIds.Contains(agenda.UsuarioId))
            .Select(agenda => agenda.Id);

        var atividades = contexto.Atividades
            .Where(atividade => agendas.Contains(atividade.AgendaId))
            .Select(atividade => atividade.Id);

        var recorrencias = await contexto.RecorrenciaAtividades
            .Where(recorrencia => atividades.Contains(recorrencia.AtividadeId))
            .ExecuteDeleteAsync(cancellationToken);

        var compartilhamentos = await contexto.AgendaCompartilhamentos
            .Where(compartilhamento =>
                agendas.Contains(compartilhamento.AgendaId) ||
                usuariosIds.Contains(compartilhamento.UsuarioId))
            .ExecuteDeleteAsync(cancellationToken);

        var atividadesExpurgadas = await contexto.Atividades
            .Where(atividade => agendas.Contains(atividade.AgendaId))
            .ExecuteDeleteAsync(cancellationToken);

        var agendasExpurgadas = await contexto.Agendas
            .Where(agenda => usuariosIds.Contains(agenda.UsuarioId))
            .ExecuteDeleteAsync(cancellationToken);

        var credenciais = await contexto.Users
            .Where(usuario => usuariosIds.Contains(usuario.Id))
            .ExecuteDeleteAsync(cancellationToken);

        var usuarios = await contexto.Usuarios
            .Where(usuario => usuariosIds.Contains(usuario.Id))
            .ExecuteDeleteAsync(cancellationToken);

        return new ContagemExpurgo(
            Usuarios: usuarios,
            Credenciais: credenciais,
            Agendas: agendasExpurgadas,
            Atividades: atividadesExpurgadas,
            Recorrencias: recorrencias,
            Compartilhamentos: compartilhamentos);
    }

    private async Task<ContagemExpurgo> ExpurgarAgendasExpiradasAsync(
        DateTime limite,
        int tamanhoLote,
        CancellationToken cancellationToken)
    {
        var total = new ContagemExpurgo();

        while (true)
        {
            var agendasIds = await contexto.Agendas
                .Where(agenda =>
                    agenda.FoiExcluido &&
                    agenda.ExcluidoEm != null &&
                    agenda.ExcluidoEm <= limite)
                .OrderBy(agenda => agenda.ExcluidoEm)
                .Select(agenda => agenda.Id)
                .Take(tamanhoLote)
                .ToListAsync(cancellationToken);

            if (agendasIds.Count == 0)
            {
                break;
            }

            var atividades = contexto.Atividades
                .Where(atividade => agendasIds.Contains(atividade.AgendaId))
                .Select(atividade => atividade.Id);

            var recorrencias = await contexto.RecorrenciaAtividades
                .Where(recorrencia => atividades.Contains(recorrencia.AtividadeId))
                .ExecuteDeleteAsync(cancellationToken);

            var compartilhamentos = await contexto.AgendaCompartilhamentos
                .Where(compartilhamento => agendasIds.Contains(compartilhamento.AgendaId))
                .ExecuteDeleteAsync(cancellationToken);

            var atividadesExpurgadas = await contexto.Atividades
                .Where(atividade => agendasIds.Contains(atividade.AgendaId))
                .ExecuteDeleteAsync(cancellationToken);

            var agendasExpurgadas = await contexto.Agendas
                .Where(agenda => agendasIds.Contains(agenda.Id))
                .ExecuteDeleteAsync(cancellationToken);

            total += new ContagemExpurgo(
                Agendas: agendasExpurgadas,
                Atividades: atividadesExpurgadas,
                Recorrencias: recorrencias,
                Compartilhamentos: compartilhamentos);
        }

        return total;
    }

    private async Task<ContagemExpurgo> ExpurgarAtividadesExpiradasAsync(
        DateTime limite,
        int tamanhoLote,
        CancellationToken cancellationToken)
    {
        var total = new ContagemExpurgo();

        while (true)
        {
            var atividadesIds = await contexto.Atividades
                .Where(atividade =>
                    atividade.FoiExcluido &&
                    atividade.ExcluidoEm != null &&
                    atividade.ExcluidoEm <= limite)
                .OrderBy(atividade => atividade.ExcluidoEm)
                .Select(atividade => atividade.Id)
                .Take(tamanhoLote)
                .ToListAsync(cancellationToken);

            if (atividadesIds.Count == 0)
            {
                break;
            }

            var recorrencias = await contexto.RecorrenciaAtividades
                .Where(recorrencia => atividadesIds.Contains(recorrencia.AtividadeId))
                .ExecuteDeleteAsync(cancellationToken);

            var atividadesExpurgadas = await contexto.Atividades
                .Where(atividade => atividadesIds.Contains(atividade.Id))
                .ExecuteDeleteAsync(cancellationToken);

            total += new ContagemExpurgo(
                Atividades: atividadesExpurgadas,
                Recorrencias: recorrencias);
        }

        return total;
    }

    private async Task<int> ExpurgarEmLotesAsync<T>(
        IQueryable<T> consulta,
        int tamanhoLote,
        CancellationToken cancellationToken)
        where T : EntidadeBase
    {
        var total = 0;

        while (true)
        {
            var ids = await consulta
                .OrderBy(entidade => entidade.ExcluidoEm)
                .Select(entidade => entidade.Id)
                .Take(tamanhoLote)
                .ToListAsync(cancellationToken);

            if (ids.Count == 0)
            {
                break;
            }

            total += await consulta
                .Where(entidade => ids.Contains(entidade.Id))
                .ExecuteDeleteAsync(cancellationToken);
        }

        return total;
    }

    private readonly record struct ContagemExpurgo(
        int Usuarios = 0,
        int Credenciais = 0,
        int Agendas = 0,
        int Atividades = 0,
        int Recorrencias = 0,
        int Compartilhamentos = 0)
    {
        public static ContagemExpurgo operator +(
            ContagemExpurgo esquerda,
            ContagemExpurgo direita)
            => new(
                esquerda.Usuarios + direita.Usuarios,
                esquerda.Credenciais + direita.Credenciais,
                esquerda.Agendas + direita.Agendas,
                esquerda.Atividades + direita.Atividades,
                esquerda.Recorrencias + direita.Recorrencias,
                esquerda.Compartilhamentos + direita.Compartilhamentos);
    }
}
