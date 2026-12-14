-- Tâche 0.11 — Créateur d'un tournoi.
-- À appliquer après 008_auth.sql. Le script est transactionnel et réexécutable.
BEGIN;

-- Compte qui a créé le tournoi : il peut le gérer. NULL pour les tournois créés avant cette colonne.
ALTER TABLE tournoi ADD COLUMN IF NOT EXISTS id_createur INT;

DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'fk_tournoi_createur') THEN
        ALTER TABLE tournoi
            ADD CONSTRAINT fk_tournoi_createur FOREIGN KEY (id_createur) REFERENCES utilisateur (id_utilisateur);
    END IF;
END $$;

CREATE INDEX IF NOT EXISTS ix_tournoi_createur ON tournoi (id_createur);

COMMIT;
