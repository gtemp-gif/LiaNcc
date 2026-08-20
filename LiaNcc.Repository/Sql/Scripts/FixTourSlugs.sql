-- Script di pulizia e normalizzazione degli Slug dei Tour nel Database
-- Questo script e' idempotente.

UPDATE dbo.Tours
SET Slug = REPLACE(REPLACE(REPLACE(REPLACE(LOWER(TRIM(TRIM('/' FROM TRIM(
    REPLACE(REPLACE(REPLACE(Slug, '%2F', '/'), '%2f', '/'), '/tour/', '/')
)))), ' ', '-'), '//', '/'), '--', '-'), '--', '-')
WHERE Slug LIKE '%/%' OR Slug LIKE '% %' OR Slug LIKE '%\%%' OR Slug LIKE '/tour/%';

-- Correzione specifica per i tour segnalati
UPDATE dbo.Tours
SET Slug = 'matera-pietrapertosa-castelmezzano'
WHERE Slug LIKE '%matera-pietrapertosa-castelmezzano%' OR Slug LIKE '%pietrapertosa%';

UPDATE dbo.Tours
SET Slug = 'miglionico-grottole-grassano'
WHERE Slug LIKE '%miglionico-grottole-grassano%' OR Slug LIKE '%miglionico%';

UPDATE dbo.Tours
SET Slug = 'aliano-carlo-levi'
WHERE Slug LIKE '%aliano%' OR Slug LIKE '%carlo%levi%';

PRINT 'Normalizzazione degli slug dei Tour completata con successo.';
