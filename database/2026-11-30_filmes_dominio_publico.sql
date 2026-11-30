-- Filmes em domínio público com vídeo e pôster, para o catálogo ter o que assistir.
-- Rodar no banco t3_grupo_6 DEPOIS de 2026-11-07_assinaturas.sql (classificação e duração)
-- e de 2026-11-17_respostas_curtidas_tokens_video.sql (coluna VideoUrl). É idempotente.
--
-- - Os 4 filmes que já estavam no catálogo ganham vídeo e pôster, só onde esses campos estão vazios
--   (não sobrescreve o que um administrador já tenha cadastrado).
-- - Os 6 filmes novos só são inseridos se ainda não existirem (mesmo título e ano).
--
-- Vídeos: arquivos MP4 do Internet Archive (archive.org), em domínio público.
-- Pôsteres: Wikimedia Commons; o link Special:FilePath leva sempre à versão atual da imagem.
-- Se um link sair do ar, o site mostra a capa ilustrada no lugar do pôster, e o administrador
-- troca o endereço em Meu perfil -> Administração -> Filmes.

BEGIN;

-- ------------------------------------------------------------
-- 1. Filmes que já estavam no catálogo
-- ------------------------------------------------------------
WITH dados ("Titulo", "Ano", "VideoUrl", "PosterUrl", "Minutos") AS (
    VALUES
    ('Nosferatu', 1922,
     'https://archive.org/download/nosferatu_201508/dom-6567newnosferatu.mp4',
     'https://commons.wikimedia.org/wiki/Special:FilePath/Nosferatu.jpg?width=600', 93),
    ('O Gabinete do Dr. Caligari', 1920,
     'https://archive.org/download/TheCabinetOfDr.Caligari1920FULLMOVIE/The%20Cabinet%20of%20Dr.%20Caligari%20%281920%29%20FULL%20MOVIE.mp4',
     'https://commons.wikimedia.org/wiki/Special:FilePath/The_Cabinet_of_Doctor_Caligari_Movie_poster.jpg?width=600', 74),
    ('Viagem à Lua', 1902,
     'https://archive.org/download/Levoyagedanslalune/Le_voyage_dans_la_lune_A_trip_to_the_moon__Georges_Mlis_1902_512kb.mp4',
     'https://commons.wikimedia.org/wiki/Special:FilePath/Voyage_dans_la_Lune_affiche.jpg?width=600', 12),
    ('A Noite dos Mortos-Vivos', 1968,
     'https://archive.org/download/Night.Of.The.Living.Dead_1080p/NightOfTheLivingDead_720p_512kb.mp4',
     'https://commons.wikimedia.org/wiki/Special:FilePath/Night_Of_The_Living_Dead_(1968)_-_Poster.jpg?width=600', 96)
)
UPDATE "Movies" m
SET "VideoUrl" = COALESCE(m."VideoUrl", d."VideoUrl"),
    "PosterUrl" = COALESCE(m."PosterUrl", d."PosterUrl"),
    "RuntimeMinutes" = COALESCE(m."RuntimeMinutes", d."Minutos")
FROM dados d
WHERE m."Title" = d."Titulo"
  AND (m."ReleaseDate" IS NULL OR extract(year FROM m."ReleaseDate") = d."Ano");

-- ------------------------------------------------------------
-- 2. Filmes novos
-- ------------------------------------------------------------
-- Classificação indicativa: estimada pelo grupo (0 = livre); ajustável no painel do administrador.
WITH dados ("Title", "Description", "ReleaseDate", "Language", "Director", "PosterUrl", "Genres",
            "AgeRating", "RuntimeMinutes", "VideoUrl") AS (
    VALUES
    ('A General',
     'Durante a Guerra Civil americana, um maquinista persegue sozinho a locomotiva que espiões roubaram, levando junto a mulher que ama.',
     DATE '1926-12-31', 'Inglês', 'Buster Keaton e Clyde Bruckman',
     'https://commons.wikimedia.org/wiki/Special:FilePath/The_general_movie_poster.jpg?width=600',
     ARRAY['Comedia', 'Acao']::text[], 0, 79,
     'https://archive.org/download/The_General_Buster_Keaton/The_General.mp4'),
    ('Bancando o Águia',
     'Um projecionista que sonha ser detetive é acusado de um roubo e, ao adormecer na cabine, entra no filme que está exibindo.',
     DATE '1924-04-21', 'Inglês', 'Buster Keaton',
     'https://commons.wikimedia.org/wiki/Special:FilePath/Sherlock_jr_poster.jpg?width=600',
     ARRAY['Comedia']::text[], 0, 46,
     'https://archive.org/download/silent-sherlock-jr-/Sherlock%20Jr..mp4'),
    ('O Fantasma da Ópera',
     'Nos subterrâneos da Ópera de Paris, um homem mascarado se apaixona por uma jovem cantora e faz de tudo para que ela brilhe.',
     DATE '1925-09-06', 'Inglês', 'Rupert Julian',
     'https://commons.wikimedia.org/wiki/Special:FilePath/Phantom_of_the_opera_1925_poster.jpg?width=600',
     ARRAY['Terror', 'Romance']::text[], 12, 107,
     'https://archive.org/download/ThePhantomOfTheOpera_364/ThePhantomOfTheOperaPresentedByMoviePowder_512kb.mp4'),
    ('Jejum de Amor',
     'Um editor de jornal tenta impedir que a ex-mulher, sua melhor repórter, largue a profissão para se casar, usando uma grande reportagem como isca.',
     DATE '1940-01-18', 'Inglês', 'Howard Hawks',
     'https://commons.wikimedia.org/wiki/Special:FilePath/His_Girl_Friday_(1940_poster).jpg?width=600',
     ARRAY['Comedia', 'Romance']::text[], 10, 92,
     'https://archive.org/download/his_girl_friday/his_girl_friday.mp4'),
    ('Curva do Destino',
     'Um pianista pega carona pelos Estados Unidos para reencontrar a namorada, e uma morte inesperada na estrada muda o rumo da viagem.',
     DATE '1945-11-30', 'Inglês', 'Edgar G. Ulmer',
     'https://commons.wikimedia.org/wiki/Special:FilePath/Detour_(poster).jpg?width=600',
     ARRAY['Crime', 'Suspense']::text[], 14, 68,
     'https://archive.org/download/Detour/Detour.mp4'),
    ('Carnaval das Almas',
     'Depois de sobreviver a um acidente de carro, uma organista se muda para outra cidade e passa a ser perseguida por uma figura pálida.',
     DATE '1962-09-26', 'Inglês', 'Herk Harvey',
     'https://commons.wikimedia.org/wiki/Special:FilePath/Carnival_of_Souls_(1962_one-sheet_poster).jpg?width=600',
     ARRAY['Terror', 'Suspense']::text[], 14, 83,
     'https://archive.org/download/CarnivalofSouls/CarnivalOfSouls.mp4')
)
INSERT INTO "Movies" ("Title", "Description", "ReleaseDate", "Language", "Director", "PosterUrl", "Genres",
                      "AgeRating", "RuntimeMinutes", "VideoUrl")
SELECT d."Title", d."Description", d."ReleaseDate", d."Language", d."Director", d."PosterUrl", d."Genres",
       d."AgeRating", d."RuntimeMinutes", d."VideoUrl"
FROM dados d
WHERE NOT EXISTS (
    SELECT 1 FROM "Movies" m
    WHERE m."Title" = d."Title"
      AND extract(year FROM m."ReleaseDate") = extract(year FROM d."ReleaseDate")
);

COMMIT;
