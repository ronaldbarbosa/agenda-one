using AgendaOne.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AgendaOne.Infrastructure.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261203140000_AdicionarExcecoesOcorrencia")]
partial class AdicionarExcecoesOcorrencia : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "AtividadeOcorrencias",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                AtividadeId = table.Column<Guid>(type: "uuid", nullable: false),
                DataInicioOriginal = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                DataInicio = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                DataFim = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                Titulo = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                Descricao = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                PermiteConflito = table.Column<bool>(type: "boolean", nullable: true),
                AntecedenciaNotificacaoMinutos = table.Column<int>(type: "integer", nullable: true),
                Removida = table.Column<bool>(type: "boolean", nullable: false),
                CriadoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                AtualizadoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                FoiExcluido = table.Column<bool>(type: "boolean", nullable: false),
                ExcluidoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AtividadeOcorrencias", x => x.Id);
                table.ForeignKey(
                    name: "FK_AtividadeOcorrencias_Atividades_AtividadeId",
                    column: x => x.AtividadeId,
                    principalTable: "Atividades",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_AtividadeOcorrencias_AtividadeId_DataInicioOriginal",
            table: "AtividadeOcorrencias",
            columns: new[] { "AtividadeId", "DataInicioOriginal" },
            unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
        => migrationBuilder.DropTable(name: "AtividadeOcorrencias");

    protected override void BuildTargetModel(ModelBuilder modelBuilder)
        => AppDbContextModelSnapshot.ConstruirModeloAtual(modelBuilder);
}
