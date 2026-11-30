-- Mais 10 filmes em domínio público com vídeo e imagem de capa.
-- Rodar no banco t3_grupo_6 DEPOIS de 2026-11-30_filmes_dominio_publico.sql. É idempotente:
-- cada filme só é inserido se ainda não existir (mesmo título e ano).
--
-- Vídeos: arquivos MP4 do Internet Archive (archive.org), em domínio público.
-- Capas: Wikimedia Commons. Quando o Commons não tem o cartaz do filme, a capa é uma foto de cena
-- (Nada É Sagrado, A Casa dos Maus Espíritos, A Pequena Loja dos Horrores, Mortos que Matam).
-- Se um link sair do ar, o site mostra a capa ilustrada, e o administrador troca o endereço em
-- Meu perfil -> Administração -> Filmes.
-- Classificação indicativa: estimada pelo grupo (0 = livre); ajustável no painel do administrador.

BEGIN;

WITH dados ("Title", "Description", "ReleaseDate", "Language", "Director", "PosterUrl", "Genres",
            "AgeRating", "RuntimeMinutes", "VideoUrl") AS (
    VALUES
    ('O Homem Mosca',
     'Um rapaz do interior que tenta impressionar a noiva promete escalar a fachada de uma loja de departamentos e acaba pendurado no ponteiro de um relógio.',
     DATE '1923-04-01', 'Inglês', 'Fred C. Newmeyer e Sam Taylor',
     'https://commons.wikimedia.org/wiki/Special:FilePath/Safety_last_poster.jpg?width=600',
     ARRAY['Comedia']::text[], 0, 73,
     'https://archive.org/download/silent-safety-last/Safety%20Last%21.mp4'),
    ('Steamboat Bill Jr.',
     'Um estudante desajeitado volta para ajudar o pai, dono de um velho barco a vapor, e precisa provar seu valor em meio a uma tempestade.',
     DATE '1928-05-12', 'Inglês', 'Charles Reisner',
     'https://commons.wikimedia.org/wiki/Special:FilePath/Steamboat_Bill,_Jr._(United_Artists,_1928)._Pressbook_01.jpg?width=600',
     ARRAY['Comedia', 'Acao']::text[], 0, 69,
     'https://archive.org/download/SteamboatBillJr/Steamboat_Bill.Jr_512kb.mp4'),
    ('O Mundo Perdido',
     'Uma expedição à Amazônia encontra um planalto isolado onde dinossauros ainda vivem, e um deles acaba levado para Londres.',
     DATE '1925-02-02', 'Inglês', 'Harry O. Hoyt',
     'https://commons.wikimedia.org/wiki/Special:FilePath/The_Lost_World_(1925)_-_film_poster.jpg?width=600',
     ARRAY['Fantasia', 'FiccaoCientifica', 'Acao']::text[], 0, 68,
     'https://archive.org/download/TheLostWorld/TheLostWorldPresentedByMoviePowder.mp4'),
    ('Irene, a Teimosa',
     'Durante a Grande Depressão, uma herdeira excêntrica contrata um morador de rua como mordomo, sem desconfiar do passado dele.',
     DATE '1936-09-06', 'Inglês', 'Gregory La Cava',
     'https://commons.wikimedia.org/wiki/Special:FilePath/My_Man_Godfrey_(1936_poster_-_Style_C).jpg?width=600',
     ARRAY['Comedia', 'Romance']::text[], 0, 95,
     'https://archive.org/download/MyManGodfrey1936/MyManGodfrey1936.mp4'),
    ('Nada É Sagrado',
     'Um repórter transforma uma jovem supostamente condenada por envenenamento em celebridade nacional, sem saber que ela está perfeitamente saudável.',
     DATE '1937-11-25', 'Inglês', 'William A. Wellman',
     'https://commons.wikimedia.org/wiki/Special:FilePath/Fredric_March_and_Carole_Lombard_in_Nothing_Sacred_3.jpg?width=600',
     ARRAY['Comedia', 'Romance']::text[], 0, 74,
     'https://archive.org/download/NothingSacred/NothingSacred.mp4'),
    ('Com as Horas Contadas',
     'Um contador descobre que foi envenenado e tem poucos dias de vida, que ele usa para descobrir quem o matou.',
     DATE '1950-04-30', 'Inglês', 'Rudolph Maté',
     'https://commons.wikimedia.org/wiki/Special:FilePath/D.O.A._(1950_poster).jpg?width=600',
     ARRAY['Crime', 'Suspense']::text[], 14, 84,
     'https://archive.org/download/D.o.a.VideoQualityUpgrade/D.o.a.VideoQualityUpgrade.mp4'),
    ('The Hitch-Hiker',
     'Dois amigos a caminho de uma pescaria dão carona a um assassino foragido, que os obriga a atravessar o deserto mexicano.',
     DATE '1953-03-20', 'Inglês', 'Ida Lupino',
     'https://commons.wikimedia.org/wiki/Special:FilePath/The_Hitch-Hiker_(1953_poster).jpeg?width=600',
     ARRAY['Crime', 'Suspense']::text[], 14, 71,
     'https://archive.org/download/Hitch_Hiker/Hitch-Hiker.mp4'),
    ('A Casa dos Maus Espíritos',
     'Um milionário oferece dinheiro a cinco convidados que aceitarem passar a noite numa casa mal-assombrada, trancados até o amanhecer.',
     DATE '1959-02-17', 'Inglês', 'William Castle',
     'https://commons.wikimedia.org/wiki/Special:FilePath/Vincent_Price_in_House_on_Haunted_Hill.jpg?width=600',
     ARRAY['Terror', 'Suspense']::text[], 14, 75,
     'https://archive.org/download/The_House_On_Haunted_Hill/The_House_On_Haunted_Hill.mp4'),
    ('A Pequena Loja dos Horrores',
     'O atendente atrapalhado de uma floricultura cria uma planta exótica que faz sucesso com os clientes, mas que só cresce com sangue humano.',
     DATE '1960-09-14', 'Inglês', 'Roger Corman',
     'https://commons.wikimedia.org/wiki/Special:FilePath/Little_Shop_of_Horrors_cast.JPG?width=600',
     ARRAY['Comedia', 'Terror']::text[], 12, 73,
     'https://archive.org/download/The.Little.Shop.of.Horrors.60/The.Little.Shop.of.Horrors.60.mp4'),
    ('Mortos que Matam',
     'Único sobrevivente de uma praga que transformou a humanidade em criaturas noturnas, um cientista passa os dias caçando-as e as noites trancado em casa.',
     DATE '1964-03-08', 'Inglês', 'Ubaldo Ragona e Sidney Salkow',
     'https://commons.wikimedia.org/wiki/Special:FilePath/Vincent_Price_(Last_Man_on_Earth)_3.JPG?width=600',
     ARRAY['Terror', 'FiccaoCientifica']::text[], 14, 87,
     'https://archive.org/download/lastmanonearth/Last%20Man%20on%20Earth.mp4')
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
