-- À appliquer une fois sur la base existante avant de déployer la tâche 7.2.
-- Les tables métier existantes sont conservées ; ces ajouts rendent le tirage persistable.
BEGIN;
-- Les statuts décrivent l'avancement, indépendamment de la visibilité.
ALTER TABLE tournoi ADD COLUMN IF NOT EXISTS est_public BOOLEAN;
UPDATE tournoi AS t
SET est_public = EXISTS (
    SELECT 1 FROM statut AS s WHERE s.id_statut = t.id_statut
        AND lower(s.libelle) IN ('public', 'inscriptions ouvertes', 'en cours', 'terminé')
)
WHERE t.est_public IS NULL;
ALTER TABLE tournoi ALTER COLUMN est_public SET DEFAULT FALSE;
ALTER TABLE tournoi ALTER COLUMN est_public SET NOT NULL;
ALTER TABLE combat ADD COLUMN IF NOT EXISTS tour_poule INT;
ALTER TABLE combat ADD COLUMN IF NOT EXISTS position_poule INT;
ALTER TABLE combat ADD COLUMN IF NOT EXISTS est_conditionnel BOOLEAN NOT NULL DEFAULT FALSE;
ALTER TABLE combat ADD COLUMN IF NOT EXISTS est_bye BOOLEAN NOT NULL DEFAULT FALSE;

COMMIT;
