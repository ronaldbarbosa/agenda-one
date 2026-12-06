using AgendaOne.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AgendaOne.Infrastructure.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261203160000_LimitesDuracaoAgendaOpcionais")]
public sealed class LimitesDuracaoAgendaOpcionais : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<TimeSpan>(
            name: "DuracaoMinimaAtividade",
            table: "Agendas",
            type: "interval",
            nullable: true,
            oldClrType: typeof(TimeSpan),
            oldType: "interval");

        migrationBuilder.AlterColumn<TimeSpan>(
            name: "DuracaoMaximaAtividade",
            table: "Agendas",
            type: "interval",
            nullable: true,
            oldClrType: typeof(TimeSpan),
            oldType: "interval");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            "UPDATE \"Agendas\" SET \"DuracaoMinimaAtividade\" = INTERVAL '30 minutes' " +
            "WHERE \"DuracaoMinimaAtividade\" IS NULL;");
        migrationBuilder.Sql(
            "UPDATE \"Agendas\" SET \"DuracaoMaximaAtividade\" = INTERVAL '120 minutes' " +
            "WHERE \"DuracaoMaximaAtividade\" IS NULL;");

        migrationBuilder.AlterColumn<TimeSpan>(
            name: "DuracaoMinimaAtividade",
            table: "Agendas",
            type: "interval",
            nullable: false,
            oldClrType: typeof(TimeSpan),
            oldType: "interval",
            oldNullable: true);

        migrationBuilder.AlterColumn<TimeSpan>(
            name: "DuracaoMaximaAtividade",
            table: "Agendas",
            type: "interval",
            nullable: false,
            oldClrType: typeof(TimeSpan),
            oldType: "interval",
            oldNullable: true);
    }
}
