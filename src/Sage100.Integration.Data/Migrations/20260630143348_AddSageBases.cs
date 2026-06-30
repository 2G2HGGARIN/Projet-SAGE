using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sage100.Integration.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddSageBases : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SageBases",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Label = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    RaisonSociale = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    ComptableName = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: false),
                    CommercialeName = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
                    CompanyServer = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    CompanyDatabaseName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    SageUser = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    SagePassword = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SageBases", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SageBases_ComptableName",
                table: "SageBases",
                column: "ComptableName",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SageBases");
        }
    }
}
