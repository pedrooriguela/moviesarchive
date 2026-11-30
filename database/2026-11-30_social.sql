-- Social: perfil privado, pedidos para seguir, bloqueio e avisos de seguidores.
-- Rodar uma única vez no banco t3_grupo_6, DEPOIS de 2026-11-17_notificacoes_plano.sql. É idempotente.
--
-- O que muda:
--   Users          "IsPrivate": perfil privado (só seguidores aprovados veem avaliações, listas e seguidores)
--   UserFollowers  "IsAccepted": falso enquanto o pedido para seguir um perfil privado espera resposta.
--                  Quem já segue alguém continua seguindo (o padrão é verdadeiro).
--   UserBlocks     tabela nova: quem bloqueou quem
--   Notifications  três tipos novos (NewFollower, FollowRequested, FollowAccepted), sem filme,
--                  avaliação nem convite

BEGIN;

ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "IsPrivate" boolean NOT NULL DEFAULT false;

ALTER TABLE "UserFollowers" ADD COLUMN IF NOT EXISTS "IsAccepted" boolean NOT NULL DEFAULT true;
-- Pedidos pendentes de cada pessoa, do mais antigo para o mais novo
CREATE INDEX IF NOT EXISTS "IX_UserFollowers_Pending"
    ON "UserFollowers" ("FollowingId", "CreatedAt") WHERE NOT "IsAccepted";

CREATE TABLE IF NOT EXISTS "UserBlocks" (
    -- Quem bloqueou
    "BlockerId" uuid NOT NULL,
    -- Quem foi bloqueado
    "BlockedId" uuid NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT "PK_UserBlocks" PRIMARY KEY ("BlockerId", "BlockedId"),
    CONSTRAINT "FK_UserBlocks_Users_BlockerId"
        FOREIGN KEY ("BlockerId") REFERENCES "Users" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_UserBlocks_Users_BlockedId"
        FOREIGN KEY ("BlockedId") REFERENCES "Users" ("Id") ON DELETE CASCADE,
    CONSTRAINT "CK_UserBlocks_NoSelfBlock"
        CHECK ("BlockerId" <> "BlockedId")
);
CREATE INDEX IF NOT EXISTS "IX_UserBlocks_BlockedId" ON "UserBlocks" ("BlockedId");

-- As regras de tipo só são redefinidas se ainda não aceitarem os avisos de seguidores
-- (rodar de novo não desfaz o que um script posterior tenha ampliado).
DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint
        WHERE conname = 'CK_Notifications_Type'
          AND pg_get_constraintdef(oid) LIKE '%NewFollower%'
    ) THEN
        ALTER TABLE "Notifications" DROP CONSTRAINT IF EXISTS "CK_Notifications_Type";
        ALTER TABLE "Notifications" ADD CONSTRAINT "CK_Notifications_Type"
            CHECK ("Type" IN ('ReviewLiked', 'ReplyLiked', 'ReviewReplied', 'ReplyReplied',
                              'PlanInviteReceived', 'PlanInviteAccepted', 'PlanInviteDeclined',
                              'NewFollower', 'FollowRequested', 'FollowAccepted'));
    END IF;

    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint
        WHERE conname = 'CK_Notifications_Target'
          AND pg_get_constraintdef(oid) LIKE '%NewFollower%'
    ) THEN
        ALTER TABLE "Notifications" DROP CONSTRAINT IF EXISTS "CK_Notifications_Target";
        ALTER TABLE "Notifications" ADD CONSTRAINT "CK_Notifications_Target"
            CHECK (
                ("Type" IN ('ReviewLiked', 'ReplyLiked', 'ReviewReplied', 'ReplyReplied')
                    AND "MovieId" IS NOT NULL AND "ReviewId" IS NOT NULL AND "FamilyInviteId" IS NULL)
                OR
                ("Type" IN ('PlanInviteReceived', 'PlanInviteAccepted', 'PlanInviteDeclined')
                    AND "FamilyInviteId" IS NOT NULL
                    AND "MovieId" IS NULL AND "ReviewId" IS NULL AND "ResponseId" IS NULL)
                OR
                -- Avisos de seguidores: só quem fez (ActorId) e quem recebe (UserId)
                ("Type" IN ('NewFollower', 'FollowRequested', 'FollowAccepted')
                    AND "MovieId" IS NULL AND "ReviewId" IS NULL AND "ResponseId" IS NULL AND "FamilyInviteId" IS NULL)
            );
    END IF;
END $$;

COMMIT;
