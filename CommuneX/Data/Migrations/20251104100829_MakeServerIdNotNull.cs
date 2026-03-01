using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CommuneX.Data.Migrations
{
    public partial class MakeServerIdNotNull : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
-- 0) Tạo server 'Default' nếu chưa có
IF NOT EXISTS (SELECT 1 FROM dbo.Servers WHERE Name = N'Default')
BEGIN
    INSERT INTO dbo.Servers (Name, CreatedAt) VALUES (N'Default', GETUTCDATE());
END
DECLARE @sid INT = (SELECT TOP 1 Id FROM dbo.Servers WHERE Name = N'Default' ORDER BY Id);

-- 1) Gán ServerId hợp lệ cho mọi Room còn NULL hoặc 0
UPDATE dbo.Rooms SET ServerId = @sid WHERE ServerId IS NULL OR ServerId = 0;

-- 2) Tháo ràng buộc/index phụ thuộc trước khi ALTER COLUMN
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_Rooms_Servers_ServerId')
    ALTER TABLE dbo.Rooms DROP CONSTRAINT FK_Rooms_Servers_ServerId;

IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Rooms_ServerId' AND object_id = OBJECT_ID('dbo.Rooms'))
    DROP INDEX IX_Rooms_ServerId ON dbo.Rooms;

IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Rooms_ServerId_Type_Name' AND object_id = OBJECT_ID('dbo.Rooms'))
    DROP INDEX IX_Rooms_ServerId_Type_Name ON dbo.Rooms;

-- 3) Đổi cột về NOT NULL
ALTER TABLE dbo.Rooms ALTER COLUMN ServerId INT NOT NULL;

-- 4) Tạo lại FK (CASCADE) và các index
ALTER TABLE dbo.Rooms WITH CHECK
ADD CONSTRAINT FK_Rooms_Servers_ServerId
FOREIGN KEY (ServerId) REFERENCES dbo.Servers(Id)
ON DELETE CASCADE;

CREATE INDEX IX_Rooms_ServerId ON dbo.Rooms(ServerId);

CREATE UNIQUE INDEX IX_Rooms_ServerId_Type_Name
ON dbo.Rooms(ServerId, Type, Name);
");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
-- Down: trở về trạng thái cho phép NULL

-- Tháo FK + index
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_Rooms_Servers_ServerId')
    ALTER TABLE dbo.Rooms DROP CONSTRAINT FK_Rooms_Servers_ServerId;

IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Rooms_ServerId' AND object_id = OBJECT_ID('dbo.Rooms'))
    DROP INDEX IX_Rooms_ServerId ON dbo.Rooms;

IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Rooms_ServerId_Type_Name' AND object_id = OBJECT_ID('dbo.Rooms'))
    DROP INDEX IX_Rooms_ServerId_Type_Name ON dbo.Rooms;

-- Đổi cột về NULLABLE
ALTER TABLE dbo.Rooms ALTER COLUMN ServerId INT NULL;

-- (tùy) có thể tạo lại index thường
CREATE INDEX IX_Rooms_ServerId ON dbo.Rooms(ServerId);
");
        }
    }
}
