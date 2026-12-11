CREATE TABLE Statut(
    Id_Statut SERIAL,
    libelle VARCHAR(100),
    description VARCHAR(100),
    PRIMARY KEY(Id_Statut)
);

CREATE TABLE Utilisateur(
    Id_Utilisateur SERIAL,
    email VARCHAR(50),
    pseudo VARCHAR(50),
    hash_password VARCHAR(255),
    est_invite BOOLEAN,
    PRIMARY KEY(Id_Utilisateur)
);

CREATE TABLE Jeu(
    Id_Jeu SERIAL,
    nom VARCHAR(100) NOT NULL,
    PRIMARY KEY(Id_Jeu),
    UNIQUE(nom)
);

CREATE TABLE Tournoi(
    Id_Tournoi SERIAL,
    nom VARCHAR(50),
    description VARCHAR(500),
    date_deb TIMESTAMP,
    est_fini BOOLEAN,
    nb_joueurs INT,
    a_poule BOOLEAN,
    a_loser_bracket BOOLEAN,
    date_fin TIMESTAMP,
    Id_Statut INT NOT NULL,
    Id_Jeu INT,
    lieu VARCHAR(100),
    date_cloture_inscriptions TIMESTAMP,
    PRIMARY KEY(Id_Tournoi),
    FOREIGN KEY(Id_Statut) REFERENCES Statut(Id_Statut),
    FOREIGN KEY(Id_Jeu) REFERENCES Jeu(Id_Jeu)
);

CREATE TABLE Poule(
    Id_Poule SERIAL,
    nom VARCHAR(50),
    nb_joueur_qualifie INT,
    Id_Tournoi INT NOT NULL,
    PRIMARY KEY(Id_Poule),
    FOREIGN KEY(Id_Tournoi) REFERENCES Tournoi(Id_Tournoi)
);

CREATE TABLE Arbre(
    Id_Arbre SERIAL,
    type VARCHAR(50),
    Id_Tournoi INT NOT NULL,
    PRIMARY KEY(Id_Arbre),
    FOREIGN KEY(Id_Tournoi) REFERENCES Tournoi(Id_Tournoi)
);

CREATE TABLE combat(
    Id_combat SERIAL,
    date_match TIMESTAMP,
    j_1_gagne BOOLEAN,
    j_2_gagne BOOLEAN,
    Id_Poule INT,
    PRIMARY KEY(Id_combat),
    FOREIGN KEY(Id_Poule) REFERENCES Poule(Id_Poule)
);

CREATE TABLE PARTICIPER(
    Id_Tournoi INT,
    Id_Utilisateur INT,
    seed INT,
    classement_final INT,
    PRIMARY KEY(Id_Tournoi, Id_Utilisateur),
    FOREIGN KEY(Id_Tournoi) REFERENCES Tournoi(Id_Tournoi),
    FOREIGN KEY(Id_Utilisateur) REFERENCES Utilisateur(Id_Utilisateur)
);

CREATE TABLE EST_DANS(
    Id_Utilisateur INT,
    Id_Poule INT,
    PRIMARY KEY(Id_Utilisateur, Id_Poule),
    FOREIGN KEY(Id_Utilisateur) REFERENCES Utilisateur(Id_Utilisateur),
    FOREIGN KEY(Id_Poule) REFERENCES Poule(Id_Poule)
);

CREATE TABLE JOUER(
    Id_Utilisateur INT,
    Id_combat INT,
    slot INT,
    score INT,
    PRIMARY KEY(Id_Utilisateur, Id_combat),
    FOREIGN KEY(Id_Utilisateur) REFERENCES Utilisateur(Id_Utilisateur),
    FOREIGN KEY(Id_combat) REFERENCES combat(Id_combat)
);

CREATE TABLE DANS_ARBRE(
    Id_combat INT,
    round INT,
    pos INT,
    Id_Arbre INT NOT NULL,
    PRIMARY KEY(Id_combat),
    FOREIGN KEY(Id_combat) REFERENCES combat(Id_combat),
    FOREIGN KEY(Id_Arbre) REFERENCES Arbre(Id_Arbre)
);

CREATE TABLE GAGNANT_VERS(
    Id_combat INT,
    slot_cible VARCHAR(50),
    Id_combat_1 INT NOT NULL,
    PRIMARY KEY(Id_combat),
    FOREIGN KEY(Id_combat) REFERENCES combat(Id_combat),
    FOREIGN KEY(Id_combat_1) REFERENCES combat(Id_combat)
);

CREATE TABLE PERDANT_VERS(
    Id_combat INT,
    slot_cible VARCHAR(50),
    Id_combat_1 INT NOT NULL,
    PRIMARY KEY(Id_combat),
    FOREIGN KEY(Id_combat) REFERENCES combat(Id_combat),
    FOREIGN KEY(Id_combat_1) REFERENCES combat(Id_combat)
);