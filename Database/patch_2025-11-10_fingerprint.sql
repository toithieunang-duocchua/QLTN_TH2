/*
    Fingerprint scheduling schema for Plumeria.
    Run once after deploying build 2025-11-10.
*/

IF OBJECT_ID('dbo.rooms', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.rooms
    (
        roomId      INT IDENTITY(1, 1) PRIMARY KEY,
        house       NVARCHAR(100) NOT NULL CONSTRAINT DF_rooms_house DEFAULT (N'Plumeria'),
        roomCode    NVARCHAR(50) NOT NULL,
        isActive    BIT NOT NULL CONSTRAINT DF_rooms_isActive DEFAULT (1),
        createdAt   DATETIME NOT NULL CONSTRAINT DF_rooms_createdAt DEFAULT (GETDATE()),
        updatedAt   DATETIME NULL
    );

    ALTER TABLE dbo.rooms
    ADD CONSTRAINT UQ_rooms_roomCode UNIQUE (roomCode);
END
GO

IF OBJECT_ID('dbo.tenants', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.tenants
    (
        tenantId    INT IDENTITY(1, 1) PRIMARY KEY,
        fullName    NVARCHAR(100) NOT NULL,
        email       NVARCHAR(200) NULL,
        phone       NVARCHAR(50) NULL,
        roomId      INT NOT NULL,
        createdAt   DATETIME NOT NULL CONSTRAINT DF_tenants_createdAt DEFAULT (GETDATE()),
        updatedAt   DATETIME NULL
    );

    ALTER TABLE dbo.tenants
    ADD CONSTRAINT FK_tenants_rooms FOREIGN KEY (roomId) REFERENCES dbo.rooms (roomId) ON DELETE CASCADE;
END
GO

IF OBJECT_ID('dbo.fingerprint_enrollments', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.fingerprint_enrollments
    (
        id            INT IDENTITY(1, 1) PRIMARY KEY,
        house         NVARCHAR(100) NOT NULL CONSTRAINT DF_fingerprint_enrollments_house DEFAULT (N'Plumeria'),
        roomId        INT NOT NULL,
        tenantId      INT NULL,
        status        VARCHAR(32) NOT NULL CONSTRAINT DF_fingerprint_enrollments_status DEFAULT ('NOT_SET'),
        lastInviteAt  DATETIME NULL,
        lastUpdateAt  DATETIME NULL,
        note          NVARCHAR(500) NULL
    );

    ALTER TABLE dbo.fingerprint_enrollments
    ADD CONSTRAINT FK_fingerprint_enrollments_room FOREIGN KEY (roomId) REFERENCES dbo.rooms (roomId);

    ALTER TABLE dbo.fingerprint_enrollments
    ADD CONSTRAINT FK_fingerprint_enrollments_tenant FOREIGN KEY (tenantId) REFERENCES dbo.tenants (tenantId);

    ALTER TABLE dbo.fingerprint_enrollments
    ADD CONSTRAINT CK_fingerprint_enrollments_status
        CHECK (status IN ('NOT_SET', 'INVITED', 'ENROLLED', 'CONFLICT'));
END
GO

IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID('dbo.fingerprint_enrollments')
      AND name = 'IX_fingerprint_enrollments_room'
)
BEGIN
    CREATE INDEX IX_fingerprint_enrollments_room ON dbo.fingerprint_enrollments (roomId, status);
END
GO

