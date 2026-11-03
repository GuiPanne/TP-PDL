-- À appliquer une fois sur la base existante avant de déployer la tâche 7.2.
-- Les tables métier existantes sont conservées ; ces ajouts rendent le tirage persistable.
BEGIN;
-- Les statuts décrivent l'avancement, indépendamment de la visibilité.
ALTER TABLE tournoi ADD COLUMN IF NOT EXISTS est_public BOOLEAN;
UPDATE tournoi AS t
SET est_public = EXISTS (
    SELECT 1 FROM statut AS s WHERE s.id_statut = t.id_statut AND lower(s.libelle) = 'public'
)
WHERE t.est_public IS NULL;
ALTER TABLE tournoi ALTER COLUMN est_public SET DEFAULT FALSE;
ALTER TABLE tournoi ALTER COLUMN est_public SET NOT NULL;
ALTER TABLE combat ADD COLUMN IF NOT EXISTS tour_poule INT;
ALTER TABLE combat ADD COLUMN IF NOT EXISTS position_poule INT;
ALTER TABLE combat ADD COLUMN IF NOT EXISTS est_conditionnel BOOLEAN NOT NULL DEFAULT FALSE;

CREATE TABLE IF NOT EXISTS qualifie_vers (
    id_poule INT NOT NULL REFERENCES poule(id_poule),
    rang INT NOT NULL CHECK (rang > 0),
    id_combat INT NOT NULL REFERENCES combat(id_combat),
    slot_cible VARCHAR(50) NOT NULL CHECK (slot_cible IN ('slot_1', 'slot_2')),
    PRIMARY KEY (id_poule, rang),
    UNIQUE (id_combat, slot_cible)
);
CREATE TABLE IF NOT EXISTS place_tournoi (
    id_tournoi INT NOT NULL REFERENCES tournoi(id_tournoi),
    seed INT NOT NULL CHECK (seed > 0),
    id_utilisateur INT REFERENCES utilisateur(id_utilisateur),
    id_poule INT REFERENCES poule(id_poule),
    PRIMARY KEY (id_tournoi, seed)
);
CREATE TABLE IF NOT EXISTS seed_vers (
    id_tournoi INT NOT NULL,
    seed INT NOT NULL,
    id_combat INT NOT NULL REFERENCES combat(id_combat),
    slot_cible VARCHAR(50) NOT NULL CHECK (slot_cible IN ('slot_1', 'slot_2')),
    PRIMARY KEY (id_tournoi, seed, id_combat),
    FOREIGN KEY (id_tournoi, seed) REFERENCES place_tournoi(id_tournoi, seed),
    UNIQUE (id_combat, slot_cible)
);
COMMIT;
