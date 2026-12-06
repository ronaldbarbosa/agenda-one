using AgendaOne.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AgendaOne.Infrastructure.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261204100000_AdicionarNotificacoesPush")]
partial class AdicionarNotificacoesPush : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "NotificarCompartilhados",
            table: "Agendas",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.CreateTable(
            name: "AssinaturasPush",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UsuarioId = table.Column<Guid>(type: "uuid", nullable: false),
                Endpoint = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                ChavePublica = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                ChaveAutenticacao = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                CriadoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                AtualizadoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AssinaturasPush", x => x.Id);
                table.ForeignKey(
                    name: "FK_AssinaturasPush_Usuarios_UsuarioId",
                    column: x => x.UsuarioId,
                    principalTable: "Usuarios",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "NotificacoesPushEnviadas",
            columns: table => new
            {
                AssinaturaPushId = table.Column<Guid>(type: "uuid", nullable: false),
                AtividadeId = table.Column<Guid>(type: "uuid", nullable: false),
                DataInicioOriginal = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                DataInicioNotificada = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                EnviadaEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey(
                    "PK_NotificacoesPushEnviadas",
                    x => new { x.AssinaturaPushId, x.AtividadeId, x.DataInicioOriginal, x.DataInicioNotificada });
                table.ForeignKey(
                    name: "FK_NotificacoesPushEnviadas_AssinaturasPush_AssinaturaPushId",
                    column: x => x.AssinaturaPushId,
                    principalTable: "AssinaturasPush",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_NotificacoesPushEnviadas_Atividades_AtividadeId",
                    column: x => x.AtividadeId,
                    principalTable: "Atividades",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_AssinaturasPush_Endpoint",
            table: "AssinaturasPush",
            column: "Endpoint",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_AssinaturasPush_UsuarioId",
            table: "AssinaturasPush",
            column: "UsuarioId");

        migrationBuilder.CreateIndex(
            name: "IX_NotificacoesPushEnviadas_EnviadaEm",
            table: "NotificacoesPushEnviadas",
            column: "EnviadaEm");

        migrationBuilder.CreateIndex(
            name: "IX_NotificacoesPushEnviadas_AtividadeId",
            table: "NotificacoesPushEnviadas",
            column: "AtividadeId");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "NotificacoesPushEnviadas");
        migrationBuilder.DropTable(name: "AssinaturasPush");
        migrationBuilder.DropColumn(name: "NotificarCompartilhados", table: "Agendas");
    }

    protected override void BuildTargetModel(ModelBuilder modelBuilder)
        => AppDbContextModelSnapshot.ConstruirModeloAtual(modelBuilder);
}
