-- Público: qualquer pessoa autenticada. Privado: dono e seguidores aprovados.
-- Particular: apenas o dono. Rodar depois dos scripts de perfil de 2026-11-30.
-- A conversão de cada coluna acontece somente na sua criação. Reexecutar este
-- arquivo não redefine preferências já salvas nem reclassifica os perfis existentes.
BEGIN;

DO $$
DECLARE
    setting record;
    created_visibility boolean := false;
    constraint_name text;
BEGIN
    -- Bloqueia alterações de perfil durante a fotografia inicial das preferências.
    LOCK TABLE public."Users" IN ACCESS EXCLUSIVE MODE;

    FOR setting IN
        SELECT * FROM (VALUES
            ('PhotoVisibility',       'ShowProfilePhoto', 'public'),
            ('CoverVisibility',       'ShowProfileCover', 'public'),
            ('BioVisibility',         NULL,               'public'),
            ('GenresVisibility',      NULL,               'private'),
            ('BirthdayVisibility',    'ShowBirthDate',    'particular'),
            ('ReviewsVisibility',     'ShowReviews',      'private'),
            ('ListsVisibility',       'ShowPublicLists',  'private'),
            ('WatchlistVisibility',   'ShowWatchlist',    'particular'),
            ('ConnectionsVisibility', 'ShowFollowers',    'private'),
            ('ActivityVisibility',    NULL,               'private')
        ) AS fields(column_name, legacy_column, default_visibility)
    LOOP
        IF NOT EXISTS (
            SELECT 1 FROM pg_attribute
            WHERE attrelid = 'public."Users"'::regclass
              AND attname = setting.column_name AND NOT attisdropped
        ) THEN
            EXECUTE format('ALTER TABLE public."Users" ADD COLUMN %I text', setting.column_name);

            IF setting.legacy_column IS NULL THEN
                EXECUTE format('UPDATE public."Users" SET %I = %L',
                    setting.column_name, setting.default_visibility);
            ELSE
                -- Escolhas antigas desativadas continuam ocultas como Particular.
                -- As ativadas recebem o novo padrão combinado para a seção.
                EXECUTE format(
                    'UPDATE public."Users" SET %I = CASE WHEN %I IS FALSE THEN ''particular'' ELSE %L END',
                    setting.column_name, setting.legacy_column, setting.default_visibility);
            END IF;

            EXECUTE format('ALTER TABLE public."Users" ALTER COLUMN %I SET DEFAULT %L',
                setting.column_name, setting.default_visibility);
            EXECUTE format('ALTER TABLE public."Users" ALTER COLUMN %I SET NOT NULL', setting.column_name);
            created_visibility := true;
        END IF;

        constraint_name := 'CK_Users_' || setting.column_name;
        IF NOT EXISTS (
            SELECT 1 FROM pg_constraint
            WHERE conrelid = 'public."Users"'::regclass AND conname = constraint_name
        ) THEN
            EXECUTE format(
                'ALTER TABLE public."Users" ADD CONSTRAINT %I CHECK (%I IN (''public'', ''private'', ''particular''))',
                constraint_name, setting.column_name);
        END IF;
    END LOOP;

    IF created_visibility THEN
        UPDATE public."Users" SET "IsPrivate" = (
            'private' IN (
                "PhotoVisibility", "CoverVisibility", "BioVisibility", "GenresVisibility",
                "BirthdayVisibility", "ReviewsVisibility", "ListsVisibility", "WatchlistVisibility",
                "ConnectionsVisibility", "ActivityVisibility"
            )
        );
        ALTER TABLE public."Users" ALTER COLUMN "IsPrivate" SET DEFAULT true;
    END IF;
END $$;

COMMIT;
