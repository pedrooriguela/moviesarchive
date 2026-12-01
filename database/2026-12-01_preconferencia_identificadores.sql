-- SOMENTE LEITURA. Execute manualmente antes de adotar a nova regra de identificadores.
-- Não faz parte do atualizar-banco: não altera, renomeia nem remove nenhuma conta.
-- Retorna somente contagens, sem nomes, e-mails ou outros dados pessoais.
-- Resultado maior que zero exige avaliar os dados antigos antes de decidir sua correção.
WITH usernames_com_formato_email AS (
    SELECT "Id", regexp_replace("Name", '^\s+|\s+$', '', 'g') AS username
    FROM public."Users"
    WHERE regexp_replace("Name", '^\s+|\s+$', '', 'g')
        ~ '^[^\s@]+@[^\s@]+\.[^\s@.]+$'
)
SELECT
    count(*) AS usuarios_com_nome_em_formato_email,
    count(*) FILTER (WHERE EXISTS (
        SELECT 1 FROM public."Users" other_user
        WHERE other_user."Id" <> legacy_user."Id"
          AND lower(regexp_replace(other_user."Email", '^\s+|\s+$', '', 'g')) = lower(legacy_user.username)
    )) AS nomes_que_colidem_com_email_de_outra_conta
FROM usernames_com_formato_email legacy_user;
