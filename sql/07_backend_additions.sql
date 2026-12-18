-- ============================================================================
-- 07_backend_additions.sql  -  ARUM Bank backend: small INCREMENTAL patch
-- Safe to re-run (idempotent). Does NOT recreate or alter existing data.
--   (1) KYCDocument.DocumentType CHECK  -> adds 'StudentDeclaration'
--   (2) dbo.RefreshToken                -> refresh-token rotation + revocation
-- Run against the BankingSystem database.
-- ============================================================================
USE BankingSystem;
GO

-- (1) Replace the DocumentType CHECK constraint so it also allows 'StudentDeclaration'
DECLARE @cn SYSNAME, @sql NVARCHAR(500);
SELECT @cn = cc.name
FROM   sys.check_constraints cc
WHERE  cc.parent_object_id = OBJECT_ID('dbo.KYCDocument')
  AND  cc.definition LIKE '%DocumentType%';

IF @cn IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.check_constraints
                                   WHERE name = @cn AND definition LIKE '%StudentDeclaration%')
BEGIN
    SET @sql = N'ALTER TABLE dbo.KYCDocument DROP CONSTRAINT ' + QUOTENAME(@cn);
    EXEC (@sql);
    SET @cn = NULL;
END;

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints
               WHERE parent_object_id = OBJECT_ID('dbo.KYCDocument')
                 AND definition LIKE '%StudentDeclaration%')
    ALTER TABLE dbo.KYCDocument ADD CONSTRAINT CK_KYCDocument_DocumentType
        CHECK (DocumentType IN ('CNIC_Front', 'CNIC_Back', 'Selfie', 'Signature',
                                'SalarySlip', 'JobLetter', 'BusinessProof',
                                'FreelanceContract', 'StudentDeclaration'));
GO

-- (2) Refresh tokens: only the SHA-256 HASH is stored, never the token itself.
--     FamilyId groups a rotation chain so a reused (stolen) token revokes the whole family.
IF OBJECT_ID('dbo.RefreshToken', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.RefreshToken (
        RefreshTokenId   BIGINT IDENTITY(1,1) PRIMARY KEY,
        CustomerId       INT              NOT NULL FOREIGN KEY REFERENCES dbo.Customer(CustomerId),
        FamilyId         UNIQUEIDENTIFIER NOT NULL,
        TokenHash        CHAR(64)         NOT NULL,            -- SHA-256 hex
        JwtId            NVARCHAR(64)     NOT NULL,            -- jti of the access token issued with it
        CreatedAt        DATETIME2        NOT NULL CONSTRAINT DF_RefreshToken_CreatedAt DEFAULT SYSUTCDATETIME(),
        ExpiresAt        DATETIME2        NOT NULL,
        CreatedByIp      NVARCHAR(45)     NULL,
        UserAgent        NVARCHAR(300)    NULL,
        RevokedAt        DATETIME2        NULL,
        RevokedByIp      NVARCHAR(45)     NULL,
        RevokeReason     NVARCHAR(100)    NULL,                -- Rotated, Logout, ReuseDetected, ...
        ReplacedByTokenHash CHAR(64)      NULL
    );
    CREATE UNIQUE INDEX UX_RefreshToken_TokenHash ON dbo.RefreshToken (TokenHash);
    CREATE INDEX IX_RefreshToken_Customer_Family   ON dbo.RefreshToken (CustomerId, FamilyId) INCLUDE (RevokedAt, ExpiresAt);
END;
GO

SELECT 'Backend additions applied' AS Result;
GO
