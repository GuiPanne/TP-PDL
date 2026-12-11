-- À appliquer une fois sur la base existante (tâche « jeux »).
-- Le jeu d'un tournoi devient une référence vers la table Jeu ; la colonne libre categorie disparaît.
-- Rejouable : sur une base créée avec le nouveau Create_BDD.sql, seule la liste de jeux est complétée.
BEGIN;

CREATE TABLE IF NOT EXISTS jeu (
    id_jeu SERIAL PRIMARY KEY,
    nom VARCHAR(100) NOT NULL UNIQUE
);

ALTER TABLE tournoi ADD COLUMN IF NOT EXISTS id_jeu INT REFERENCES jeu(id_jeu);

-- Les jeux saisis en texte libre deviennent des lignes de Jeu, puis la colonne texte est supprimée.
DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM information_schema.columns
               WHERE table_name = 'tournoi' AND column_name = 'jeu') THEN
        INSERT INTO jeu (nom)
        SELECT DISTINCT trim(t.jeu) FROM tournoi AS t
        WHERE t.jeu IS NOT NULL AND trim(t.jeu) <> ''
        ON CONFLICT (nom) DO NOTHING;

        UPDATE tournoi AS t SET id_jeu = j.id_jeu
        FROM jeu AS j
        WHERE j.nom = trim(t.jeu) AND t.id_jeu IS NULL;

        ALTER TABLE tournoi DROP COLUMN jeu;
    END IF;
END $$;

ALTER TABLE tournoi DROP COLUMN IF EXISTS categorie;

INSERT INTO jeu (nom) VALUES
    ('Super Smash Bros. Ultimate'),
    ('Street Fighter 6'),
    ('Tekken 8'),
    ('Overwatch 2'),
    ('League of Legends'),
    ('Valorant'),
    ('Rocket League'),
    ('Mario Kart 8 Deluxe')
ON CONFLICT (nom) DO NOTHING;

COMMIT;
