-- Guarda a última alteração de cada lista para ordenar o feed de Comunidade.
-- Execute este arquivo no banco usado pela API antes de abrir a aba Listas.
BEGIN;

ALTER TABLE public."Lists"
    ADD COLUMN IF NOT EXISTS "UpdatedAt" timestamp with time zone;

-- As listas existentes começam com a data de criação como referência.
UPDATE public."Lists"
SET "UpdatedAt" = "CreatedAt"
WHERE "UpdatedAt" IS NULL;

ALTER TABLE public."Lists"
    ALTER COLUMN "UpdatedAt" SET DEFAULT CURRENT_TIMESTAMP,
    ALTER COLUMN "UpdatedAt" SET NOT NULL;

COMMIT;
