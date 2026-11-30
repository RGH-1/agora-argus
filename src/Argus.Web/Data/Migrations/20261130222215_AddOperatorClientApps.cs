using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Argus.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddOperatorClientApps : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "OperatorClientApps",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ClientAppId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OperatorClientApps", x => new { x.UserId, x.ClientAppId });
                    table.ForeignKey(
                        name: "FK_OperatorClientApps_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_OperatorClientApps_ClientApps_ClientAppId",
                        column: x => x.ClientAppId,
                        principalTable: "ClientApps",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_OperatorClientApps_ClientAppId",
                table: "OperatorClientApps",
                column: "ClientAppId");


            // Operators that already exist keep seeing every client, as before AA-69; an Admin narrows it on the Operators page.
            migrationBuilder.Sql("""
                INSERT INTO OperatorClientApps (UserId, ClientAppId)
                SELECT ur.UserId, c.Id
                FROM AspNetUserRoles ur
                JOIN AspNetRoles r ON r.Id = ur.RoleId AND r.Name = 'Operator'
                CROSS JOIN ClientApps c;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OperatorClientApps");
        }
    }
}
