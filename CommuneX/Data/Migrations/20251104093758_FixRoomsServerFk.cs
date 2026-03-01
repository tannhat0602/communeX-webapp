using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CommuneX.Data.Migrations
{
    public partial class FixRoomsServerFk : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. Tạo server 'Default' nếu chưa có
            migrationBuilder.Sql(@"
            IF NOT EXISTS (SELECT 1 FROM dbo.Servers WHERE Name = N'Default')
            BEGIN
                INSERT INTO dbo.Servers (Name, CreatedAt) VALUES (N'Default', GETUTCDATE());
            END
            DECLARE @sid INT = (SELECT TOP 1 Id FROM dbo.Servers WHERE Name = N'Default' ORDER BY Id);

            -- 2. Gán ServerId hợp lệ cho mọi Room còn NULL hoặc 0
            UPDATE dbo.Rooms SET ServerId = @sid WHERE ServerId IS NULL OR ServerId = 0;
            ");

            // 3. Đảm bảo index và FK nếu chưa có
            migrationBuilder.Sql(@"
            -- Xóa index nếu tồn tại
            IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Rooms_ServerId_Type_Name' AND object_id = OBJECT_ID('dbo.Rooms'))
                DROP INDEX IX_Rooms_ServerId_Type_Name ON dbo.Rooms;

            -- Xóa FK nếu tồn tại
            IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_Rooms_Servers_ServerId')
                ALTER TABLE dbo.Rooms DROP CONSTRAINT FK_Rooms_Servers_ServerId;
            ");

            // 4. Đổi cột ServerId thành NOT NULL
            migrationBuilder.Sql("ALTER TABLE dbo.Rooms ALTER COLUMN ServerId INT NOT NULL;");

            // 5. Tạo FK và các index mới
            migrationBuilder.Sql(@"
            ALTER TABLE dbo.Rooms WITH CHECK
            ADD CONSTRAINT FK_Rooms_Servers_ServerId
            FOREIGN KEY (ServerId) REFERENCES dbo.Servers(Id)
            ON DELETE CASCADE;

            CREATE INDEX IX_Rooms_ServerId ON dbo.Rooms(ServerId);
            CREATE UNIQUE INDEX IX_Rooms_ServerId_Type_Name ON dbo.Rooms(ServerId, Type, Name);
            ");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Down: quay lại trạng thái cũ (cho phép nullable và xóa FK/index)
            migrationBuilder.Sql(@"
            -- Tháo FK và index nếu có
            IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_Rooms_Servers_ServerId')
                ALTER TABLE dbo.Rooms DROP CONSTRAINT FK_Rooms_Servers_ServerId;

            IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Rooms_ServerId' AND object_id = OBJECT_ID('dbo.Rooms'))
                DROP INDEX IX_Rooms_ServerId ON dbo.Rooms;

            IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Rooms_ServerId_Type_Name' AND object_id = OBJECT_ID('dbo.Rooms'))
                DROP INDEX IX_Rooms_ServerId_Type_Name ON dbo.Rooms;

            -- Đổi cột ServerId về NULLABLE
            ALTER TABLE dbo.Rooms ALTER COLUMN ServerId INT NULL;

            -- (tùy) tạo lại index thông thường
            CREATE INDEX IX_Rooms_ServerId ON dbo.Rooms(ServerId);
            ");
        }
    }
}
