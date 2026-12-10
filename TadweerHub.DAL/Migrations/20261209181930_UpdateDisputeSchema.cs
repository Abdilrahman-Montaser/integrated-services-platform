using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TadweerHub.DAL.Migrations
{
    /// <inheritdoc />
    public partial class UpdateDisputeSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Disputes_Users_OpenedBy",
                table: "Disputes");

            migrationBuilder.DropIndex(
                name: "IX_Disputes_OrderId",
                table: "Disputes");

            migrationBuilder.RenameColumn(
                name: "Resolution",
                table: "Disputes",
                newName: "ResolutionNote");

            migrationBuilder.RenameColumn(
                name: "OpenedBy",
                table: "Disputes",
                newName: "RaisedByUserId");

            migrationBuilder.RenameColumn(
                name: "OpenedAt",
                table: "Disputes",
                newName: "CreatedAt");

            migrationBuilder.RenameIndex(
                name: "IX_Disputes_OpenedBy",
                table: "Disputes",
                newName: "IX_Disputes_RaisedByUserId");

            migrationBuilder.AlterColumn<string>(
                name: "Status",
                table: "Disputes",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "Open",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldDefaultValue: "Open");

            migrationBuilder.AlterColumn<string>(
                name: "Reason",
                table: "Disputes",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(1000)",
                oldMaxLength: 1000);

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "Disputes",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "EvidenceUrl",
                table: "Disputes",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ResolvedByAdminId",
                table: "Disputes",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Disputes_OrderId",
                table: "Disputes",
                column: "OrderId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Disputes_Users_RaisedByUserId",
                table: "Disputes",
                column: "RaisedByUserId",
                principalTable: "Users",
                principalColumn: "UserId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Disputes_Users_RaisedByUserId",
                table: "Disputes");

            migrationBuilder.DropIndex(
                name: "IX_Disputes_OrderId",
                table: "Disputes");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "Disputes");

            migrationBuilder.DropColumn(
                name: "EvidenceUrl",
                table: "Disputes");

            migrationBuilder.DropColumn(
                name: "ResolvedByAdminId",
                table: "Disputes");

            migrationBuilder.RenameColumn(
                name: "ResolutionNote",
                table: "Disputes",
                newName: "Resolution");

            migrationBuilder.RenameColumn(
                name: "RaisedByUserId",
                table: "Disputes",
                newName: "OpenedBy");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "Disputes",
                newName: "OpenedAt");

            migrationBuilder.RenameIndex(
                name: "IX_Disputes_RaisedByUserId",
                table: "Disputes",
                newName: "IX_Disputes_OpenedBy");

            migrationBuilder.AlterColumn<string>(
                name: "Status",
                table: "Disputes",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "Open",
                oldClrType: typeof(string),
                oldType: "nvarchar(30)",
                oldMaxLength: 30,
                oldDefaultValue: "Open");

            migrationBuilder.AlterColumn<string>(
                name: "Reason",
                table: "Disputes",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200);

            migrationBuilder.CreateIndex(
                name: "IX_Disputes_OrderId",
                table: "Disputes",
                column: "OrderId");

            migrationBuilder.AddForeignKey(
                name: "FK_Disputes_Users_OpenedBy",
                table: "Disputes",
                column: "OpenedBy",
                principalTable: "Users",
                principalColumn: "UserId",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
