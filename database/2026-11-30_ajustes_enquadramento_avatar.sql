-- Ajustes incrementais para enquadramento da capa e cor do avatar sem foto.
-- Compatível com instalações que já aplicaram 2026-11-30_perfil_personalizacao.sql.
BEGIN;

ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "AvatarBackgroundColor" text NOT NULL DEFAULT '#3A3A3A';
ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "CoverPositionX" integer NOT NULL DEFAULT 50;
ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "CoverPositionY" integer NOT NULL DEFAULT 50;

DO $$ BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'CK_Users_AvatarBackgroundColor') THEN
        ALTER TABLE "Users" ADD CONSTRAINT "CK_Users_AvatarBackgroundColor"
            CHECK ("AvatarBackgroundColor" ~ '^#[0-9A-Fa-f]{6}$');
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'CK_Users_CoverPositionX') THEN
        ALTER TABLE "Users" ADD CONSTRAINT "CK_Users_CoverPositionX"
            CHECK ("CoverPositionX" BETWEEN 0 AND 100);
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'CK_Users_CoverPositionY') THEN
        ALTER TABLE "Users" ADD CONSTRAINT "CK_Users_CoverPositionY"
            CHECK ("CoverPositionY" BETWEEN 0 AND 100);
    END IF;
END $$;

COMMIT;
