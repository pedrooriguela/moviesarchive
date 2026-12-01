-- Perfil público, personalização e preferências da conta.
-- A migração preserva usuários existentes e mantém a watchlist privada por padrão.
BEGIN;

ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "CoverData" bytea;
ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "CoverContentType" text;
ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "DisplayName" text;
ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "Bio" text;
ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "FavoriteGenres" text[] NOT NULL DEFAULT '{}';
ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "ThemeKey" text NOT NULL DEFAULT 'classic';
ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "FontScale" text NOT NULL DEFAULT 'normal';
ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "ProfileAccentColor" text NOT NULL DEFAULT '#D62728';
ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "ShowPublicLists" boolean NOT NULL DEFAULT true;
ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "ShowWatchlist" boolean NOT NULL DEFAULT false;
ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "ShowReviews" boolean NOT NULL DEFAULT true;
ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "ShowFollowers" boolean NOT NULL DEFAULT true;
ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "ShowBirthDate" boolean NOT NULL DEFAULT false;
ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "ShowProfilePhoto" boolean NOT NULL DEFAULT true;
ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "ShowProfileCover" boolean NOT NULL DEFAULT true;
ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "ShowListCovers" boolean NOT NULL DEFAULT true;
ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "ShowWatchlistPreview" boolean NOT NULL DEFAULT true;

-- Não inventa a data de entrada de contas antigas. Novos cadastros recebem o default.
ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "CreatedAt" timestamp with time zone;
ALTER TABLE "Users" ALTER COLUMN "CreatedAt" SET DEFAULT CURRENT_TIMESTAMP;

DO $$ BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'CK_Users_ThemeKey') THEN
        ALTER TABLE "Users" ADD CONSTRAINT "CK_Users_ThemeKey"
            CHECK ("ThemeKey" IN ('classic', 'dark', 'cinema', 'retro', 'pop', 'contrast'));
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'CK_Users_FontScale') THEN
        ALTER TABLE "Users" ADD CONSTRAINT "CK_Users_FontScale"
            CHECK ("FontScale" IN ('small', 'normal', 'large', 'xlarge'));
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'CK_Users_ProfileAccentColor') THEN
        ALTER TABLE "Users" ADD CONSTRAINT "CK_Users_ProfileAccentColor"
            CHECK ("ProfileAccentColor" ~ '^#[0-9A-Fa-f]{6}$');
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'CK_Users_FavoriteGenres') THEN
        ALTER TABLE "Users" ADD CONSTRAINT "CK_Users_FavoriteGenres"
            CHECK (cardinality("FavoriteGenres") <= 6 AND "FavoriteGenres" <@
                ARRAY['Acao','Comedia','Crime','Drama','Fantasia','FiccaoCientifica','Romance','Suspense','Terror']::text[]);
    END IF;
END $$;

COMMIT;
