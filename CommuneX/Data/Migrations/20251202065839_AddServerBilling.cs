using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace CommuneX.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddServerBilling : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ServerPlans",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Code = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    MonthlyPrice = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    MaxMembers = table.Column<int>(type: "int", nullable: false),
                    MaxTextChannels = table.Column<int>(type: "int", nullable: false),
                    MaxVoiceChannels = table.Column<int>(type: "int", nullable: false),
                    MaxUploadSizeMb = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ServerPlans", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ServerSubscriptions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ServerId = table.Column<int>(type: "int", nullable: false),
                    PlanId = table.Column<int>(type: "int", nullable: false),
                    OwnerId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    TotalPrice = table.Column<decimal>(type: "decimal(18,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ServerSubscriptions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ServerSubscriptions_AspNetUsers_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ServerSubscriptions_ServerPlans_PlanId",
                        column: x => x.PlanId,
                        principalTable: "ServerPlans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ServerSubscriptions_Servers_ServerId",
                        column: x => x.ServerId,
                        principalTable: "Servers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ServerPayments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SubscriptionId = table.Column<int>(type: "int", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Currency = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Provider = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    ProviderTransactionCode = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    PaidAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ServerPayments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ServerPayments_ServerSubscriptions_SubscriptionId",
                        column: x => x.SubscriptionId,
                        principalTable: "ServerSubscriptions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "ServerPlans",
                columns: new[] { "Id", "Code", "Description", "MaxMembers", "MaxTextChannels", "MaxUploadSizeMb", "MaxVoiceChannels", "MonthlyPrice", "Name" },
                values: new object[,]
                {
                    { 1, "FREE", "Gói mặc định cho mọi máy chủ", 100, 10, 8, 5, 0m, "Free" },
                    { 2, "BOOST1", "Tăng giới hạn cơ bản cho server", 300, 30, 50, 10, 99000m, "Boost 1" },
                    { 3, "BOOST2", "Giới hạn cao hơn giống server boost", 1000, 100, 100, 30, 199000m, "Boost 2" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_ServerPayments_SubscriptionId",
                table: "ServerPayments",
                column: "SubscriptionId");

            migrationBuilder.CreateIndex(
                name: "IX_ServerSubscriptions_OwnerId",
                table: "ServerSubscriptions",
                column: "OwnerId");

            migrationBuilder.CreateIndex(
                name: "IX_ServerSubscriptions_PlanId",
                table: "ServerSubscriptions",
                column: "PlanId");

            migrationBuilder.CreateIndex(
                name: "IX_ServerSubscriptions_ServerId_IsActive",
                table: "ServerSubscriptions",
                columns: new[] { "ServerId", "IsActive" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ServerPayments");

            migrationBuilder.DropTable(
                name: "ServerSubscriptions");

            migrationBuilder.DropTable(
                name: "ServerPlans");
        }
    }
}
