-- Tâche 1.2 — Inscription et connexion des utilisateurs.
-- À appliquer après BDD/Create_BDD.sql, BDD/Insert_BDD.sql et 007_2_tournament_creation.sql.
-- Le script est transactionnel et réexécutable.
BEGIN;

-- Rôle administrateur : faux par défaut, l'inscription ne crée jamais d'administrateur.
ALTER TABLE utilisateur ADD COLUMN IF NOT EXISTS est_admin BOOLEAN NOT NULL DEFAULT FALSE;

-- Un compte est invité ou ne l'est pas : NULL n'a pas de sens.
UPDATE utilisateur SET est_invite = FALSE WHERE est_invite IS NULL;
ALTER TABLE utilisateur ALTER COLUMN est_invite SET DEFAULT FALSE;
ALTER TABLE utilisateur ALTER COLUMN est_invite SET NOT NULL;

-- Pseudo (identifiant de connexion) et e-mail uniques, sans tenir compte de la casse.
CREATE UNIQUE INDEX IF NOT EXISTS ux_utilisateur_pseudo ON utilisateur (lower(pseudo));
CREATE UNIQUE INDEX IF NOT EXISTS ux_utilisateur_email ON utilisateur (lower(email));

-- Jeu de démonstration : ses hashs étaient factices (« $2b$12$e3hv...hash1 »), personne ne pouvait se connecter.
-- Ils reçoivent le hash bcrypt (coût 12) du mot de passe de démonstration « Demo1234! ».
-- Les invités (est_invite) n'ont pas de compte : le serveur refuse leur connexion.
UPDATE utilisateur
SET hash_password = '$2a$12$ZSi5irxFVDwMc7H5pYN7i.97M9WTUHleyf3My9T6W3odVb2bcnDMK'
WHERE hash_password LIKE '%...%';

-- Administrateur de démonstration : pseudo « Admin », mot de passe « Admin1234! ».
-- À supprimer ou à remplacer par un vrai compte (autre mot de passe) avant tout déploiement réel.
INSERT INTO utilisateur (email, pseudo, hash_password, est_invite, est_admin)
VALUES ('admin@latournante.fr', 'Admin', '$2a$12$NfI1OaJgSub4DlG7evXd8emEmAkivnSYa2D2VAWDT7njhxzZUE2GS', FALSE, TRUE)
ON CONFLICT DO NOTHING;

COMMIT;
