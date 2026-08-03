-- Migration: Add Password Reset Token Tracking Fields
-- Date: 2026-07-24
-- Purpose: Enable secure single-use password reset tokens

ALTER TABLE AspNetUsers
ADD PasswordResetTokenHash NVARCHAR(500) NULL,
    PasswordResetTokenCreatedAt DATETIME2 NULL,
    PasswordResetTokenUsed BIT NOT NULL DEFAULT 0;

GO
