-- ==========================================
-- JEU DE DONNÉES DE DÉMONSTRATION
-- ==========================================

-- Statuts
INSERT INTO Statut (Id_Statut, libelle, description) VALUES 
(1, 'Inscriptions ouvertes', 'Les joueurs peuvent s''inscrire au tournoi'),
(2, 'En cours', 'Le tournoi a commencé, matchs en direct'),
(3, 'Terminé', 'Le tournoi est achevé, podium figé');

-- Utilisateurs
INSERT INTO Utilisateur (Id_Utilisateur, email, pseudo, hash_password, est_invite) VALUES 
(1, 'alice@esport.com', 'Alice_Vador', '$2b$12$e3hv...hash1', FALSE),
(2, 'bob@esport.com', 'BobTheSlayer', '$2b$12$e3hv...hash2', FALSE),
(3, 'charlie@esport.com', 'Charlie_K', '$2b$12$e3hv...hash3', FALSE),
(4, 'david@esport.com', 'Dudu_92', '$2b$12$e3hv...hash4', FALSE),
(5, 'eve@esport.com', 'EveOnline', '$2b$12$e3hv...hash5', FALSE),
(6, 'frank@esport.com', 'Frankie_B', '$2b$12$e3hv...hash6', FALSE),
(7, 'grace@esport.com', 'GraceHop', '$2b$12$e3hv...hash7', TRUE),
(8, 'hugo@esport.com', 'HugoBoss', '$2b$12$e3hv...hash8', FALSE),
(9, 'isabelle@esport.com', 'IsaGamer', '$2b$12$e3hv...hash9', FALSE),
(10, 'julien@esport.com', 'JujuBrothers', '$2b$12$e3hv...hash10', FALSE),
(11, 'kevin@esport.com', 'KevTheLegend', '$2b$12$e3hv...hash11', TRUE),
(12, 'lea@esport.com', 'LeaGaming', '$2b$12$e3hv...hash12', FALSE),
(13, 'maxime@esport.com', 'Max_Power', '$2b$12$e3hv...hash13', FALSE),
(14, 'nina@esport.com', 'Nina_Rich', '$2b$12$e3hv...hash14', FALSE),
(15, 'oscar@esport.com', 'Oscar_W', '$2b$12$e3hv...hash15', TRUE),
(16, 'paul@esport.com', 'Paul_M', '$2b$12$e3hv...hash16', FALSE),
(17, 'queen@esport.com', 'QueenBee', '$2b$12$e3hv...hash17', FALSE),
(18, 'rayan@esport.com', 'Ray_Ban', '$2b$12$e3hv...hash18', FALSE),
(19, 'sam@esport.com', 'Sam_Fisher', '$2b$12$e3hv...hash19', FALSE),
(20, 'thomas@esport.com', 'Tom_Clancy', '$2b$12$e3hv...hash20', TRUE),
(21, 'uma@esport.com', 'Uma_Thurman', '$2b$12$e3hv...hash21', FALSE),
(22, 'victor@esport.com', 'Victor_H', '$2b$12$e3hv...hash22', FALSE),
(23, 'wendy@esport.com', 'Wendy_P', '$2b$12$e3hv...hash23', FALSE),
(24, 'zlatan@esport.com', 'Zlatan_I', '$2b$12$e3hv...hash24', FALSE);

-- Jeux proposés à la création d'un tournoi
INSERT INTO Jeu (Id_Jeu, nom) VALUES 
(1, 'Super Smash Bros. Ultimate'),
(2, 'Street Fighter II'),
(3, 'Street Fighter 6'),
(4, 'Tekken 8'),
(5, 'Overwatch 2'),
(6, 'League of Legends'),
(7, 'Valorant'),
(8, 'Rocket League'),
(9, 'Mario Kart 8 Deluxe');

-- Tournois
INSERT INTO Tournoi (Id_Tournoi, nom, description, date_deb, est_fini, nb_joueurs, a_poule, a_loser_bracket, date_fin, Id_Statut, Id_Jeu, lieu, date_cloture_inscriptions) VALUES 
(1, 'La Tournante - Mega Smash Cup', 'Grand tournoi officiel de rentrée avec 24 participants, phases de poules et double élimination.', '2026-06-10 13:00:00', FALSE, 24, TRUE, TRUE, '2026-06-10 23:00:00', 2, 1, 'Salle E-sport Arena, Lyon', '2026-06-05 23:59:00'),
(2, 'Retro Gaming Cup #1', 'Tournoi de lancement rétro-gaming (Terminé)', '2026-04-01 10:00:00', TRUE, 8, FALSE, FALSE, '2026-04-01 18:00:00', 3, 2, 'En ligne (Discord)', '2026-03-25 23:59:00');

-- Poules (4 poules de 6 joueurs pour le Tournoi 1)
INSERT INTO Poule (Id_Poule, nom, nb_joueur_qualifie, Id_Tournoi) VALUES 
(1, 'Poule A', 2, 1),
(2, 'Poule B', 2, 1),
(3, 'Poule C', 2, 1),
(4, 'Poule D', 2, 1);

-- Arbres de tournoi
INSERT INTO Arbre (Id_Arbre, type, Id_Tournoi) VALUES 
(1, 'Winner Bracket', 1),
(2, 'Loser Bracket', 1);

-- Combats
INSERT INTO combat (Id_combat, date_match, j_1_gagne, j_2_gagne, Id_Poule) VALUES 
(1, '2026-06-10 13:30:00', TRUE, FALSE, 1),
(2, '2026-06-10 14:00:00', FALSE, TRUE, 1),
(3, '2026-06-10 13:30:00', TRUE, FALSE, 2),
(4, '2026-06-10 14:00:00', TRUE, FALSE, 2),
(5, '2026-06-10 13:30:00', TRUE, FALSE, 3),
(6, '2026-06-10 14:00:00', FALSE, TRUE, 3),
(7, '2026-06-10 13:30:00', TRUE, FALSE, 4),
(8, '2026-06-10 14:00:00', TRUE, FALSE, 4),
(9, '2026-06-10 16:00:00', FALSE, FALSE, NULL),
(10, '2026-06-10 16:30:00', FALSE, FALSE, NULL);

-- Inscriptions
INSERT INTO PARTICIPER (Id_Tournoi, Id_Utilisateur, seed, classement_final) VALUES 
(1, 1, 1, NULL), (1, 2, 2, NULL), (1, 3, 3, NULL), (1, 4, 4, NULL),
(1, 5, 5, NULL), (1, 6, 6, NULL), (1, 7, 7, NULL), (1, 8, 8, NULL),
(1, 9, 9, NULL), (1, 10, 10, NULL), (1, 11, 11, NULL), (1, 12, 12, NULL),
(1, 13, 13, NULL), (1, 14, 14, NULL), (1, 15, 15, NULL), (1, 16, 16, NULL),
(1, 17, 17, NULL), (1, 18, 18, NULL), (1, 19, 19, NULL), (1, 20, 20, NULL),
(1, 21, 21, NULL), (1, 22, 22, NULL), (1, 23, 23, NULL), (1, 24, 24, NULL);

INSERT INTO PARTICIPER (Id_Tournoi, Id_Utilisateur, seed, classement_final) VALUES 
(2, 1, 1, 1), (2, 2, 2, 2), (2, 3, 3, 3), (2, 4, 4, 4),
(2, 5, 5, 5), (2, 6, 6, 6), (2, 7, 7, 7), (2, 8, 8, 8);

-- Répartition dans les poules
INSERT INTO EST_DANS (Id_Utilisateur, Id_Poule) VALUES 
(1, 1), (2, 1), (3, 1), (4, 1), (5, 1), (6, 1),
(7, 2), (8, 2), (9, 2), (10, 2), (11, 2), (12, 2),
(13, 3), (14, 3), (15, 3), (16, 3), (17, 3), (18, 3),
(19, 4), (20, 4), (21, 4), (22, 4), (23, 4), (24, 4);

-- Scores
INSERT INTO JOUER (Id_Utilisateur, Id_combat, slot, score) VALUES 
(1, 1, 1, 3), (2, 1, 2, 1),
(3, 2, 1, 0), (4, 2, 2, 3),
(5, 3, 1, 3), (6, 3, 2, 2),
(7, 4, 1, 3), (8, 4, 2, 0),
(9, 5, 1, 3), (10, 5, 2, 1),
(11, 6, 1, 1), (12, 6, 2, 3),
(13, 7, 1, 3), (14, 7, 2, 2),
(15, 8, 1, 3), (16, 8, 2, 0);

-- Arbres et progression
INSERT INTO DANS_ARBRE (Id_combat, round, pos, Id_Arbre) VALUES 
(9, 1, 1, 1),
(10, 1, 2, 1);

INSERT INTO GAGNANT_VERS (Id_combat, slot_cible, Id_combat_1) VALUES 
(1, 'slot_1', 9),
(2, 'slot_2', 9);

INSERT INTO PERDANT_VERS (Id_combat, slot_cible, Id_combat_1) VALUES 
(1, 'slot_1', 10);

-- ==========================================
-- SYNCHRONISATION DES SÉQUENCES SERIAL
-- ==========================================
SELECT setval('statut_id_statut_seq', (SELECT MAX(Id_Statut) FROM Statut));
SELECT setval('utilisateur_id_utilisateur_seq', (SELECT MAX(Id_Utilisateur) FROM Utilisateur));
SELECT setval('jeu_id_jeu_seq', (SELECT MAX(Id_Jeu) FROM Jeu));
SELECT setval('tournoi_id_tournoi_seq', (SELECT MAX(Id_Tournoi) FROM Tournoi));
SELECT setval('poule_id_poule_seq', (SELECT MAX(Id_Poule) FROM Poule));
SELECT setval('arbre_id_arbre_seq', (SELECT MAX(Id_Arbre) FROM Arbre));
SELECT setval('combat_id_combat_seq', (SELECT MAX(Id_combat) FROM combat));