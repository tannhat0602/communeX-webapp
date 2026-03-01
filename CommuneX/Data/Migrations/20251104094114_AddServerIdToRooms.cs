using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CommuneX.Data.Migrations
{
    public partial class AddServerIdToRooms : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Thêm cột ServerId vào bảng Rooms nếu chưa có
            migrationBuilder.AddColumn<int>(
                name: "ServerId",
                table: "Rooms",
                type: "int",
                nullable: true);

            // Thêm cột Type vào bảng Rooms
            migrationBuilder.AddColumn<int>(
                name: "Type",
                table: "Rooms",
                type: "int",
                nullable: false,
                defaultValue: 0);

            // Tạo bảng Servers
            migrationBuilder.CreateTable(
                name: "Servers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    IconUrl = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    OwnerId = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Servers", x => x.Id);
                });

            // Tạo index cho ServerId
            migrationBuilder.CreateIndex(
                name: "IX_Rooms_ServerId",
                table: "Rooms",
                column: "ServerId");

            // Tạo khóa ngoại liên kết Rooms với Servers
            migrationBuilder.AddForeignKey(
                name: "FK_Rooms_Servers_ServerId",
                table: "Rooms",
                column: "ServerId",
                principalTable: "Servers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull); // Cho phép set null khi xóa server
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Xóa bảng Servers khi rollback
            migrationBuilder.DropTable(name: "Servers");

            // Xóa index và cột liên quan đến ServerId
            migrationBuilder.DropIndex(
                name: "IX_Rooms_ServerId",
                table: "Rooms");

            migrationBuilder.DropColumn(
                name: "ServerId",
                table: "Rooms");

            migrationBuilder.DropColumn(
                name: "Type",
                table: "Rooms");
        }
    }
}
