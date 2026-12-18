# -*- coding: utf-8 -*-
"""Rework de la maison : blockout du rez-de-chaussee en donnees (couloir inferieur, cuisine, salon).

- Chaque piece = plateformes, blocs (volumes pleins), grappins, leviers, cles, plafond, chemins.
- verifier() controle chaque deplacement d'un chemin avec la physique du proto 2,5D (v6) :
    marche <= 0,25 m (0,25-0,45 = double saut), trou <= 0,45 m en courant, corde du grappin <= 0,62 m,
    hauteur libre >= 0,15 m (on passe) / >= 0,40 m (on peut sauter).
- dessiner() produit une coupe de blockout par piece (docs/niveaux/rework/).
Les memes donnees serviront a construire le blockout 3D dans Blender.
Coordonnees : X monde (m), h = hauteur au-dessus du sol du rez-de-chaussee (-2,60). Couloir de jeu Y = 2,15.
"""
import math, os
try:
    from PIL import Image, ImageDraw, ImageFont
except ImportError:      # dans Blender : seules les donnees servent
    Image = None

COURSE = 0.60          # m/s (proto v6)
T_GRAPPIN, T_LANCEUR, T_LEVIER = 1.2, 0.8, 0.8

def P(nom, x0, x1, h, sorte="plat"):
    return dict(nom=nom, x0=x0, x1=x1, h=h, sorte=sorte)

def B(nom, x0, x1, h0, h1, sorte="bloc"):
    return dict(nom=nom, x0=x0, x1=x1, h0=h0, h1=h1, sorte=sorte)

# ============================================================================ 3. COULOIR INFERIEUR
COULOIR = dict(
    titre="3. Couloir inférieur (nouveau)", x0=12.3, x1=29.0,
    plafond=[(12.3, 2.40), (15.3, 0.20), (15.3, 5.20), (17.6, 5.20), (17.6, 3.60), (29.0, 3.60)],
    note_plafond="dessous de l'escalier, cage d'escalier, puis hall en double hauteur (3,60)",
    portes=[(17.6, "ouverture dans N2_MurDroit"), (29.0, "porte vitrée de la cuisine (fermée : poignée-levier)")],
    plateformes=[
        P("sol", 12.45, 29.0, 0.0, "sol"),
        P("sac à dos", 17.90, 18.15, 0.22),
        P("banc", 18.20, 19.60, 0.44), P("tablette du banc (chaussures)", 18.25, 19.55, 0.20),
        P("tabouret d'entrée", 19.72, 20.02, 0.50),
        P("radiateur en fonte", 20.10, 20.90, 0.62),
        P("console d'entrée", 21.05, 22.45, 0.80), P("tablette de la console", 21.10, 22.40, 0.25),
        P("carton 1", 22.60, 23.10, 0.62), P("carton 2", 23.10, 23.60, 0.84),
        P("carton 3", 23.60, 24.10, 1.06), P("carton 4", 24.10, 24.60, 1.28),
        P("carton des DONS (ouvert)", 24.60, 25.20, 1.50, "rabats"),
        P("étagère à chapeaux", 18.40, 24.40, 1.72),
        P("cimaise haute (cadres)", 19.00, 27.40, 2.20),
        P("armoire à chaussures", 27.75, 28.65, 1.30),
        P("dessus de la lanterne G2", 27.76, 28.04, 2.58),   # 18/12/2026 : on se pose sur la lanterne pour prendre K2
    ],
    blocs=[
        B("dessous du banc", 18.20, 19.60, 0.41, 0.44, "plafond"),
        B("dessous de la console", 21.05, 22.45, 0.77, 0.80, "plafond"),
        # 13/12/2026 (retours de Rafael) : on passait au travers des meubles du bas -> blocs pleins, et les fentes entre eux
        # (dont on ne ressortait pas) sont comblées : banc -> tabouret -> radiateur -> console -> cartons fait un escalier
        B("carton couché (plein)", 22.60, 23.60, 0.0, 0.40),
        B("banc (plein)", 18.20, 19.60, 0.0, 0.44), B("console d'entrée (pleine)", 21.05, 22.45, 0.0, 0.80),
        B("comblement banc -> radiateur (sous le tabouret)", 19.60, 20.10, 0.0, 0.50),
        B("comblement console -> cartons", 22.45, 22.60, 0.0, 0.62),
        B("carton C sous l'escalier (plein)", 13.00, 13.35, 0.0, 0.28),
        B("cartons empilés", 22.60, 23.10, 0.40, 0.62), B("", 23.10, 23.60, 0.40, 0.84),
        B("", 23.60, 24.10, 0.0, 1.06), B("", 24.10, 24.60, 0.0, 1.28), B("", 24.60, 25.20, 0.0, 1.50),
        B("", 17.90, 18.15, 0.0, 0.22), B("assise du tabouret", 19.72, 20.02, 0.47, 0.50, "plafond"), B("radiateur (sur pieds)", 20.10, 20.90, 0.10, 0.62),
        B("étagère à chapeaux", 18.40, 24.40, 1.69, 1.72, "plafond"),
        B("cimaise haute", 19.00, 27.40, 2.17, 2.20, "plafond"),
        B("", 27.75, 28.65, 0.0, 1.30),
        B("porte de la cuisine", 28.98, 29.02, 0.0, 2.10, "porte"),
        B("chapeau melon", 21.90, 22.10, 1.72, 1.84, "obstacle"), B("vase", 23.00, 23.12, 2.20, 2.36, "obstacle"),
        B("lanterne G2 (abat-jour)", 27.76, 28.04, 2.44, 2.58),
    ],
    grappins=[("G1 lampe suspendue", 18.50, 2.45), ("G2 suspension du hall", 27.90, 2.45)],
    leviers=[("poignée de porte", 28.95, 1.05)],
    cles=[("K1 sous l'escalier", 13.6, 0.05), ("K2 au-dessus de G2", 27.90, 2.75), ("K3 dans le carton DONS", 24.90, 1.15)],
    dangers=[("aspirateur-robot (patrouille du sol)", 22.6, 28.5, 0.05)],
    chemins={
        "1. Principal (forcé)": ((255, 205, 40), [
            (15.5, 0.0, "m"), (17.9, 0.0, "m"), (18.0, 0.22, "s"), (18.35, 0.44, "s"), (19.6, 0.44, "m"),
            (19.85, 0.50, "s"), (20.2, 0.62, "s"), (20.9, 0.62, "m"), (21.15, 0.80, "s"), (22.4, 0.80, "m"),
            (22.7, 0.62, "c"), (23.2, 0.84, "s"), (23.7, 1.06, "s"), (24.2, 1.28, "s"), (24.7, 1.50, "s"),
            (24.3, 1.72, "s"), (18.45, 1.72, "m"), (18.50, 2.45, "g"), (18.8, 2.20, "c"), (27.35, 2.20, "m"),
            (27.90, 2.45, "g"), (28.2, 1.30, "c"), (28.6, 1.30, "m"), (28.95, 1.05, "v"), (28.95, 0.0, "c"),
            (29.1, 0.0, "m")]),
        "2. Bas (exploration)": ((60, 220, 255), [
            (15.5, 0.0, "m"), (13.6, 0.0, "m"), (15.5, 0.0, "m"), (17.9, 0.0, "m")]),   # 13/12 : le dessous des meubles est plein
    },
)

# ============================================================================ 4. CUISINE (deplacee, agrandie)
# Positions = celles des meubles du N3 apres deplacement (X +12,0 ; +12,8 apres la boite a pois ; +18,05 coin du chat).
CUISINE = dict(
    titre="4. Cuisine (déplacée, agrandie, boucle forcée)", x0=29.0, x1=43.5,
    plafond=[(29.0, 3.0), (43.5, 3.0)], note_plafond="plafond à 3,00",
    portes=[(29.0, "porte depuis le couloir"), (43.5, "baie vers le salon (barrière bébé : loquet-levier)")],
    plateformes=[
        P("sol", 29.0, 43.5, 0.0, "sol"),
        P("gobelet", 29.865, 29.975, 0.12), P("seau", 30.16, 30.44, 0.30),
        P("chaise", 30.55, 30.97, 0.46), P("réhausseur", 30.64, 30.90, 0.58), P("table (nappe)", 30.94, 31.89, 0.755),
        P("tiroir bas", 31.865, 32.25, 0.21), P("tiroir du milieu (levier)", 32.01, 32.25, 0.45, "levier"),
        P("tiroir haut", 32.105, 32.25, 0.68),
        P("plan de travail A", 32.21, 34.25, 0.90), P("bocal", 32.50, 32.64, 1.12), P("boîte à pois", 32.80, 32.98, 1.08),
        P("marmite", 33.90, 34.16, 1.05),
        P("fond de l'évier", 34.30, 35.00, 0.70, "piege"),
        P("plan de travail B", 35.05, 36.24, 0.90), P("grille-pain (lanceur)", 35.42, 35.70, 1.11, "lanceur"),
        P("cuisinière", 36.24, 37.04, 0.90),
        P("plan de travail C", 37.04, 41.60, 0.90), P("boîte à pain", 40.85, 41.20, 1.12),
        P("bocaux empilés", 41.28, 41.48, 1.34),
        P("étagère ouverte basse", 36.60, 41.10, 1.55), P("étagère ouverte haute", 36.80, 42.60, 2.20),
        P("dessus du frigo", 42.60, 43.30, 1.80),
        P("gamelle", 41.75, 41.97, 0.08),
        # objets ramenés au bord des étagères (03/12/2026) : obstacles à sauter
        P("étagère murale (épices)", 35.30, 36.40, 1.83),
        P("épices 0", 35.384, 35.456, 1.95), P("épices 1", 35.544, 35.616, 1.95), P("épices 2", 35.704, 35.776, 1.95),
        P("épices 3", 35.884, 35.956, 1.95), P("épices 4", 36.124, 36.196, 1.95),
        P("pot (basse) 0", 37.043, 37.157, 1.73), P("pot (basse) 1", 37.343, 37.457, 1.73),
        P("livres (basse)", 38.004, 38.531, 1.81),
        P("pot (basse) 2", 39.043, 39.157, 1.73), P("pot (basse) 3", 39.343, 39.457, 1.73),
        P("plante (basse)", 39.79, 40.01, 1.74),
        P("pot (haute) 4", 37.543, 37.657, 2.38), P("assiettes debout", 37.79, 38.19, 2.42),
        P("pot (haute) 5", 38.343, 38.457, 2.38), P("livres (haute)", 40.204, 40.681, 2.435),
        P("plante (haute)", 40.89, 41.11, 2.40),
        P("pot (haute) 6", 41.543, 41.657, 2.38), P("pot (haute) 7", 42.043, 42.157, 2.38),
        # 13/12/2026 : les tablettes T1-T6 du mur du frigo (coin du chat) sont supprimées (retours de Rafael)
    ],
    blocs=[
        B("dessous de la table", 30.94, 31.89, 0.64, 0.66, "plafond"),
        B("meubles bas", 32.25, 34.30, 0.0, 0.86), B("meubles bas (après l'évier)", 35.00, 41.60, 0.0, 0.86),
        B("sous l'évier", 34.30, 35.00, 0.0, 0.67),   # 18/12/2026 : le bloc ne couvre plus la cuve, on descend dans l'évier chercher K1 B("cuisinière", 36.24, 37.04, 0.0, 0.90),
        B("placard haut", 31.95, 34.45, 1.50, 2.25),
        B("", 29.865, 29.975, 0.0, 0.12), B("", 30.16, 30.44, 0.0, 0.30), B("", 30.55, 30.97, 0.43, 0.46),
        B("", 32.50, 32.64, 0.90, 1.12), B("", 32.80, 32.98, 0.90, 1.08), B("", 33.90, 34.16, 0.90, 1.05),
        B("", 35.42, 35.70, 0.90, 1.11), B("", 40.85, 41.20, 0.90, 1.12), B("", 41.28, 41.48, 0.90, 1.34),
        B("étagère basse", 36.60, 41.10, 1.52, 1.55, "plafond"), B("étagère haute", 36.80, 42.60, 2.17, 2.20, "plafond"),
        B("frigo", 42.60, 43.30, 0.0, 1.80), B("barrière bébé", 43.40, 43.50, 0.0, 0.80, "porte"),
        B("", 41.75, 41.97, 0.0, 0.08),
        B("étagère murale", 35.30, 36.40, 1.80, 1.83, "plafond"),
        B("", 35.384, 35.456, 1.83, 1.95), B("", 35.544, 35.616, 1.83, 1.95), B("", 35.704, 35.776, 1.83, 1.95),
        B("", 35.884, 35.956, 1.83, 1.95), B("", 36.124, 36.196, 1.83, 1.95),
        B("", 37.043, 37.157, 1.55, 1.73), B("", 37.343, 37.457, 1.55, 1.73), B("", 38.004, 38.531, 1.55, 1.81),
        B("", 39.043, 39.157, 1.55, 1.73), B("", 39.343, 39.457, 1.55, 1.73), B("", 39.79, 40.01, 1.55, 1.74),
        B("", 37.543, 37.657, 2.20, 2.38), B("", 37.79, 38.19, 2.20, 2.42), B("", 38.343, 38.457, 2.20, 2.38),
        B("", 40.204, 40.681, 2.20, 2.435), B("", 40.89, 41.11, 2.20, 2.40),
        B("", 41.543, 41.657, 2.20, 2.38), B("", 42.043, 42.157, 2.20, 2.38),
    ],
    grappins=[("G1 poignée du placard", 34.39, 1.50), ("G2 poêle (barre à ustensiles)", 36.45, 1.95),
              ("G3 crochet au-dessus de la poêle", 36.40, 2.55)],   # 13/12 : pour monter sur l'étagère haute,
    leviers=[("cuillère (tiroir du milieu)", 32.215, 0.25), ("loquet de la barrière", 43.40, 1.00)],
    cles=[("K1 fond de l'évier", 34.70, 0.73), ("K2 bout de l'étagère haute", 42.45, 2.25), ("K3 gamelle du chat", 41.86, 0.11)],
    dangers=[("plaques chaudes (gauche)", 36.29, 36.49, 0.92), ("plaques chaudes (droite)", 36.79, 36.99, 0.92)],   # 13/12 : on peut sautiller entre les plaques,
    chemins={
        "1. Principal (boucle forcée)": ((255, 205, 40), [
            (29.2, 0.0, "m"), (29.75, 0.0, "m"), (29.92, 0.12, "s"), (30.25, 0.30, "s"), (30.62, 0.46, "s"),
            (30.75, 0.58, "s"), (31.0, 0.755, "s"), (31.85, 0.755, "m"), (32.30, 0.90, "s"), (32.45, 0.90, "m"),
            (32.57, 1.12, "s"), (32.64, 1.12, "m"), (32.89, 1.08, "s"), (32.98, 1.08, "m"), (33.3, 0.90, "c"),
            (33.85, 0.90, "m"), (33.95, 1.05, "s"), (34.12, 1.05, "m"), (34.39, 1.50, "g"), (35.15, 0.90, "c"),
            (35.35, 0.90, "m"), (35.50, 1.11, "s"), (37.6, 0.90, "l"), (40.75, 0.90, "m"), (40.95, 1.12, "s"),
            (41.2, 1.12, "m"), (41.36, 1.34, "s"), (41.05, 1.55, "s"),
            (40.05, 1.55, "m"), (39.90, 1.74, "s"), (39.40, 1.73, "s"), (39.10, 1.73, "s"), (38.75, 1.55, "c"),
            (38.27, 1.81, "s"), (37.75, 1.55, "c"), (37.40, 1.73, "s"), (37.10, 1.73, "s"), (36.85, 1.55, "c"),
            (36.65, 1.55, "m"), (36.45, 1.95, "g"),
            (36.95, 2.20, "l"), (37.45, 2.20, "m"), (37.60, 2.38, "s"), (37.95, 2.42, "s"), (38.40, 2.38, "s"),
            (38.75, 2.20, "c"), (40.05, 2.20, "m"), (40.44, 2.435, "s"), (40.68, 2.435, "m"), (41.0, 2.40, "s"),
            (41.30, 2.20, "c"), (41.60, 2.38, "s"), (41.85, 2.20, "c"), (42.10, 2.38, "s"), (42.40, 2.20, "c"),
            (42.55, 2.20, "m"), (42.8, 1.80, "c"), (43.25, 1.80, "m"), (43.40, 1.00, "v"),
            (43.40, 0.0, "c"), (43.6, 0.0, "m")]),
        "2. Bas : tiroirs à levier": ((60, 220, 255), [
            (31.0, 0.0, "m"), (31.9, 0.0, "m"), (31.95, 0.21, "s"), (32.215, 0.25, "v"), (32.1, 0.45, "s"),
            (32.17, 0.68, "s"), (32.35, 0.90, "s")]),
        "Exploration : coin du chat (K3), sortie par le flanc du frigo": ((90, 255, 120), [
            (41.55, 0.90, "m"), (41.65, 0.0, "c"), (41.86, 0.08, "s"), (42.0, 0.08, "m"), (42.15, 0.0, "c"),
            (42.40, 0.22, "s"), (41.90, 0.46, "s"), (42.14, 0.68, "s"), (41.60, 0.90, "s"), (42.14, 1.14, "s"),
            (42.36, 1.36, "s"), (42.50, 1.58, "s"), (42.75, 1.80, "s"), (43.25, 1.80, "m")]),
    },
)

# ============================================================================ 5. SALON (deplace, agrandi)
# 15/12/2026 : rebord de fenetre abaisse de 1,10 a 1,07 (saut coussins -> rebord +0,24 trop serre : +0,21, decor Blender SAL_Fenetre_Fond_Rebord et objets du rebord abaisses de 3 cm).
# Positions = mobilier du salon apres deplacement (X +41,5 ; +44,45 a partir du panier et de la bibliotheque).
SALON = dict(
    titre="5. Salon (déplacé, agrandi, boucle forcée)", x0=43.5, x1=59.5,
    plafond=[(43.5, 2.8), (51.5, 4.5), (59.5, 2.8)], note_plafond="plafond cathédrale : 2,80 → 4,50 → 2,80",
    portes=[(43.5, "baie depuis la cuisine"), (59.5, "porte-fenêtre vers le jardin (poignée-levier)")],
    plateformes=[
        P("sol", 43.5, 59.5, 0.0, "sol"),
        P("cube", 44.12, 44.20, 0.08), P("tour de cubes", 44.32, 44.40, 0.16), P("magazines", 44.75, 45.02, 0.13),
        P("coffre à jouets", 45.12, 45.72, 0.35), P("table basse", 45.80, 46.72, 0.44),
        P("tablette de la table basse", 45.83, 46.69, 0.12), P("pouf", 46.80, 47.22, 0.42),
        P("accoudoir", 47.40, 47.58, 0.64), P("coussins du dossier (instables)", 47.58, 49.52, 0.86, "instable"),
        P("accoudoir", 49.52, 49.70, 0.64), P("rebord de fenêtre", 47.80, 49.30, 1.07),
        P("guéridon", 49.77, 50.19, 0.56), P("meuble TV", 50.27, 51.56, 0.50),
        P("étagère au-dessus de la TV", 50.30, 52.20, 1.52),
        P("âtre", 52.30, 54.45, 0.08), P("manteau de la cheminée", 52.30, 54.45, 1.15),
        P("panier en osier", 54.51, 54.69, 0.20),
        P("gradin 1", 54.70, 54.96, 0.38), P("marche", 54.818, 54.948, 0.57),
        P("gradin 2", 54.96, 55.22, 0.76), P("marche", 55.078, 55.208, 0.95),
        P("gradin 3", 55.22, 55.48, 1.14), P("marche", 55.338, 55.468, 1.33),
        P("gradin 4", 55.48, 55.74, 1.52), P("marche", 55.598, 55.728, 1.71),
        P("gradin 5 (sommet)", 55.74, 56.00, 1.90), P("pouf poire", 56.07, 56.51, 0.36),
        P("étagère haute à plantes", 47.60, 55.55, 2.10),
        P("entrait de la charpente", 47.80, 57.60, 2.75),
        P("étagère près de la porte-fenêtre", 58.30, 59.00, 1.30),
        P("banquette", 57.95, 59.20, 0.45),
    ],
    blocs=[
        B("", 44.12, 44.20, 0, 0.08), B("", 44.32, 44.40, 0, 0.16), B("", 44.75, 45.02, 0, 0.13),
        B("", 45.12, 45.72, 0, 0.35), B("dessous table", 45.80, 46.72, 0.405, 0.44, "plafond"),
        B("", 46.80, 47.22, 0, 0.42),
        B("canapé", 47.40, 49.70, 0.18, 0.64), B("coussins", 47.58, 49.52, 0.64, 0.86),
        B("dessous du rebord", 47.80, 49.30, 1.03, 1.07, "plafond"),
        B("", 49.77, 50.19, 0.53, 0.56), B("meuble TV suspendu", 50.27, 51.56, 0.10, 0.50),
        B("dessous de l'étagère", 50.30, 52.20, 1.49, 1.52, "plafond"),
        # jambages : décor en arrière-plan (27/11/2026), on traverse l'âtre DEVANT la cheminée (ils bloquaient la route)
        B("manteau", 52.30, 54.45, 1.05, 1.15), B("âtre", 52.30, 54.45, 0, 0.08),
        B("", 54.51, 54.69, 0, 0.20),
        B("bibliothèque", 54.70, 54.96, 0, 0.38), B("", 54.96, 55.22, 0, 0.76), B("", 55.22, 55.48, 0, 1.14),
        B("", 55.48, 55.74, 0, 1.52), B("", 55.74, 56.00, 0, 1.90),
        B("", 54.818, 54.948, 0.38, 0.57), B("", 55.078, 55.208, 0.76, 0.95), B("", 55.338, 55.468, 1.14, 1.33),
        B("", 55.598, 55.728, 1.52, 1.71), B("", 56.07, 56.51, 0, 0.36),
        B("étagère haute", 47.60, 55.55, 2.07, 2.10, "plafond"),
        B("entrait", 47.80, 57.60, 2.60, 2.75, "plafond"),
        B("étagère", 58.30, 59.00, 1.27, 1.30, "plafond"), B("banquette", 57.95, 59.20, 0, 0.45),
        B("porte-fenêtre", 59.48, 59.52, 0, 2.30, "porte"),
    ],
    grappins=[("G1 suspension (pendue à l'entrait)", 49.65, 1.62), ("G2 suspension en rotin", 47.70, 2.45)],
    leviers=[("poignée de la porte-fenêtre", 59.40, 1.05)],
    cles=[("K1 sous le canapé", 48.6, 0.04), ("K2 au-dessus de G1", 49.65, 1.95), ("K3 sous le meuble TV", 50.9, 0.04)],
    dangers=[("braises dans le foyer", 53.2, 53.6, 0.10)],   # réduites au fond du foyer : 0,40 m, à sauter,
    chemins={
        "1. Principal (boucle forcée)": ((255, 205, 40), [
            (43.7, 0.0, "m"), (44.05, 0.0, "m"), (44.16, 0.08, "s"), (44.36, 0.16, "s"), (44.88, 0.13, "s"),
            (45.0, 0.13, "m"), (45.3, 0.35, "s"), (45.65, 0.35, "m"), (45.9, 0.44, "s"), (46.45, 0.44, "m"),
            (46.6, 0.54, "s"), (46.7, 0.54, "m"), (46.95, 0.42, "c"), (47.15, 0.42, "m"), (47.5, 0.64, "s"),
            (47.7, 0.86, "s"), (49.45, 0.86, "m"), (49.6, 0.64, "c"), (49.85, 0.56, "c"), (50.4, 0.50, "c"),
            (51.5, 0.50, "m"), (52.35, 0.08, "c"), (54.40, 0.08, "m"), (54.60, 0.20, "s"), (54.78, 0.38, "s"),
            (54.88, 0.57, "s"), (55.02, 0.76, "s"), (55.14, 0.95, "s"), (55.28, 1.14, "s"), (55.40, 1.33, "s"),
            (55.52, 1.52, "s"), (55.66, 1.71, "s"), (55.85, 1.90, "s"), (55.45, 2.10, "s"), (47.65, 2.10, "m"),
            (47.70, 2.45, "g"), (48.0, 2.75, "l"), (57.55, 2.75, "m"), (58.5, 1.30, "c"), (59.0, 1.30, "m"),
            (59.40, 1.05, "v"), (59.40, 0.0, "c"), (59.6, 0.0, "m")]),
        "2. Haut : fenêtre, G1, étagère, manteau": ((255, 130, 30), [
            (47.62, 0.86, "m"), (47.9, 1.07, "s"), (49.25, 1.07, "m"), (49.65, 1.62, "g"), (50.4, 1.52, "c"),
            (52.15, 1.52, "m"), (52.4, 1.15, "c"), (54.40, 1.15, "m"), (54.97, 0.76, "c")]),
        "3. Bas : sous le canapé, glissade, foyer": ((60, 220, 255), [
            (47.3, 0.0, "c"), (49.7, 0.0, "m"), (50.27, 0.0, "m"), (51.56, 0.0, "gl"), (52.2, 0.0, "m"),
            (52.35, 0.08, "s"), (54.40, 0.08, "m")]),
    },
)

# ============================================================================ 6. JARDIN (a la suite du salon)
# Construit par build_jardin.py. Branche dans le proto Unity (PIECES, Rework_Gameplay.json) le 10/12/2026.
JARDIN = dict(
    titre="6. Jardin au couchant (boucle : poubelles, benne, corniche, gouttiere, fenetre)", x0=59.6, x1=75.5,
    plafond=[(59.6, 4.6), (75.5, 4.6)], note_plafond="exterieur",
    portes=[(59.6, "porte-fenetre du salon"), (67.95, "fenetre allumee (arrivee)")],
    plateformes=[
        P("sol", 59.6, 75.5, 0.0, "sol"),
        P("pot retourne", 60.73, 60.97, 0.18), P("grand pot", 61.08, 61.42, 0.36),
        P("arrosoir", 61.78, 62.02, 0.30), # 11/12/2026 : le velo (couche) est SOLIDE : on ne passe plus a travers, il faut sauter dessus. Hauteurs mesurees sur le decor JD_Velo_* :
        # pneu arriere 0,14 ; cadre / selle 0,27 (jusqu'a x = 64,21 sur le decor : on le prolonge jusqu'a la roue avant, sans trou de 0,10 m) ; roue avant 0,24 (= tremplin) ; guidon 0,41 en retrait (z), sans collision.
        P("velo : pneu arriere", 62.95, 63.20, 0.14), P("velo : cadre", 63.20, 64.05, 0.27),
        P("velo : roue avant (tremplin)", 64.05, 64.40, 0.24, "lanceur"),
        P("cagette", 67.65, 68.05, 0.36), P("composteur", 68.15, 68.60, 0.70),
        P("poubelle verte", 68.72, 69.28, 1.02), P("poubelle noire", 69.32, 69.88, 1.06),
        # 10/12/2026 : le carton (x1 = 70,80) et la benne (x0 = 71,26) etaient separes par un trou de 0,46 m (puits de 0,5 m, parois
        # 0,80 / 1,22) et une montee de +0,42 m, au-dela du double saut (0,26 + 0,21 = 0,47 m au mieux) : impossible a passer.
        # Correctif sans plateforme invisible : une pile de journaux ficeles (volume VISIBLE, cree par Proto25DReworkBuilder, sorte
        # "caisse") comble le trou. Carton -> pile : +0,18 ; pile -> benne : +0,24.
        P("carton des DONS", 70.00, 70.80, 0.80),
        # 11/12/2026 : entre le carton et la benne, le creux n'est plus comble par une pile : un FILET-TREMPLIN au sol rattrape le joueur qui tombe
        # et le renvoie sur la pile de journaux du bord de la benne (cible = nom apres « > »). On saute du carton dans le creux, on rebondit, on ressort sur la benne.
        P("filet trampoline du creux > pile de journaux sur la benne", 70.84, 71.26, 0.08, "trampoline"), P("benne bleue", 71.26, 72.54, 1.22),
        # 11/12/2026 : benne (1,22) -> etagere du nichoir (1,55) = +0,33 m en double saut sur 0,15 m seulement : tolerance quasi nulle.
        # Une 2e pile de journaux (volume visible, sorte "caisse") sur le bord gauche de la benne coupe le saut : +0,16 puis +0,17.
        P("pile de journaux sur la benne", 71.30, 71.64, 1.38, "caisse"),
        # 11/12/2026 : bout de l'allee (cle K2, x = 74,9) = cul-de-sac : on y descend de la benne (1,22 m) sans pouvoir remonter (soft-lock).
        # Filet-trampoline (volume visible) apres la cle : on y arrive en marchant, il renvoie sur la benne (cible = nom apres « > »).
        P("filet trampoline > benne bleue", 73.00, 73.45, 0.12, "trampoline"),
        P("tablette du nichoir", 70.55, 71.15, 1.55), P("tablette haute", 69.55, 70.15, 1.85),
        P("corniche", 66.78, 69.10, 2.10), P("rebord de la fenetre", 66.90, 68.77, 2.75),
    ],
    blocs=[
        B("", 60.73, 60.97, 0, 0.18), B("", 61.08, 61.42, 0, 0.36), B("", 61.78, 62.02, 0, 0.30), B("filet trampoline", 73.00, 73.45, 0, 0.12), B("velo : pneu arriere", 62.95, 63.20, 0, 0.14), B("velo : cadre", 63.20, 64.05, 0, 0.27),
        B("", 67.65, 68.05, 0, 0.36), B("", 68.15, 68.60, 0, 0.70), B("", 68.75, 69.25, 0, 1.02),
        B("", 69.35, 69.85, 0, 1.06), B("", 70.00, 70.80, 0, 0.80), B("filet trampoline du creux", 70.84, 71.26, 0, 0.08), B("", 71.30, 72.50, 0, 1.22), B("pile de journaux sur la benne", 71.30, 71.64, 1.22, 1.38),
        B("tablette du nichoir", 70.55, 71.15, 1.515, 1.55, "plafond"),
        B("tablette haute", 69.55, 70.15, 1.815, 1.85, "plafond"),
        B("corniche", 66.78, 69.10, 2.06, 2.10, "plafond"),
        B("rebord de la fenetre", 66.90, 68.77, 2.70, 2.75, "plafond"),
    ],
    grappins=[("G1 crochet de la gouttiere", 66.72, 2.45),
              ("G2 entre la tablette et la corniche", 69.30, 2.42)],   # 10/12/2026 : le saut tablette haute -> corniche (trou 0,45 m) est remplace par un grappin
    # 15/12/2026 : CHEMIN B « grimper les fleurs » : on grimpe au mur (ToyClimbZone, comme on grimpe sur les murs, sans sauter) le long du treillis de rosiers,
    # du sol jusqu'a la corniche (h 2,10). (nom, x0, x1, h0, h1, x du rebord ou on se retablit, h du rebord). Zone a gauche de x = 66,30 (atterrissage du tremplin) a droite.
    grimpes=[("treillis de rosiers", 65.74, 66.58, 0.0, 2.16, 66.95, 2.10)],
    leviers=[],
    cles=[("K1 sous la gouttiere", 66.4, 0.05), ("K2 au bout de l'allee", 74.9, 0.05)],
    dangers=[("jet de l'arroseur", 65.10, 65.40, 0.15)],
    chemins={
        "1. Principal (boucle)": ((255, 205, 40), [
            (59.7, 0.0, "m"), (60.65, 0.0, "m"), (60.85, 0.18, "s"), (61.2, 0.36, "s"), (61.55, 0.0, "c"),
            (61.68, 0.0, "m"), (61.9, 0.30, "s"), (62.3, 0.0, "c"), (62.8, 0.0, "m"), (63.05, 0.14, "s"), (63.3, 0.27, "s"), (63.8, 0.27, "m"), (64.2, 0.24, "m"),
            # le tremplin pose a x1 + 1,9 = 66,3 (verifie en Play le 10/12/2026), pas 64,75
            (66.3, 0.0, "l"), (67.55, 0.0, "m"), (67.8, 0.36, "s"),
            (68.3, 0.70, "s"), (68.55, 0.70, "m"), (68.9, 1.02, "s"), (69.2, 1.02, "m"), (69.5, 1.06, "s"), (70.2, 0.80, "c"), (70.75, 0.80, "m"),
            (70.95, 0.08, "c"), (71.47, 1.38, "l"), (71.40, 1.38, "m"), (71.05, 1.55, "s"), (70.58, 1.55, "m"), (70.1, 1.85, "s"),
            (69.58, 1.85, "m"), (69.30, 2.42, "g"), (68.95, 2.10, "c"), (66.9, 2.10, "m"),
            (66.72, 2.45, "g"), (67.0, 2.75, "l"), (67.9, 2.75, "m")]),
        "3. Treillis (grimper les fleurs)": ((255, 90, 150), [
            (65.5, 0.0, "m"), (66.15, 0.0, "m"), (66.15, 2.10, "v"), (66.85, 2.10, "m"), (67.4, 2.10, "m")]),
        "2. Allee (cle K2 et retour par le trampoline)": ((60, 200, 255), [
            (72.3, 1.22, "m"), (72.7, 0.0, "c"), (72.95, 0.0, "m"), (73.2, 0.12, "s"), (74.9, 0.0, "m"), (73.2, 0.12, "m"), (72.0, 1.22, "l")]),
    },
)

PIECES = [COULOIR, CUISINE, SALON, JARDIN]

# ============================================================================ verification
def plafond_a(piece, x):
    pts = piece["plafond"]
    for (a, ha), (b, hb) in zip(pts, pts[1:]):
        if a <= x <= b and b > a:
            return ha + (hb - ha) * (x - a) / (b - a)
    return pts[-1][1]

def dessus_bloquant(piece, x, h):
    """Hauteur libre au-dessus de (x, h) : plus bas obstacle au-dessus."""
    lim = plafond_a(piece, x)
    for b in piece["blocs"]:
        if b["x0"] < x < b["x1"] and b["h0"] > h + 0.02:      # ce qui est pose dessus = obstacle, pas plafond
            lim = min(lim, b["h0"])
    return lim - h

def verifier(piece):
    rapport, L, t = [], 0.0, 0.0
    for nom, (col, pts) in piece["chemins"].items():
        lon, tps, n_g = 0.0, 0.0, 0
        for (x0, h0, _), (x1, h1, mv) in zip(pts, pts[1:]):
            d = math.hypot(x1 - x0, h1 - h0)
            lon += d
            tps += d / COURSE
            if mv in ("s", "s2"):
                rise, gap = h1 - h0, abs(x1 - x0)
                if rise > 0.45:
                    rapport.append("✘ %s : saut impossible de +%.2f m vers x=%.2f" % (nom, rise, x1))
                elif rise > 0.25 or mv == "s2":
                    rapport.append("⚠ %s : double saut (+%.2f) vers x=%.2f" % (nom, rise, x1))
                if gap > 0.55:
                    rapport.append("✘ %s : trou trop long (%.2f m) vers x=%.2f" % (nom, gap, x1))
                libre = dessus_bloquant(piece, x0, h0)
                if libre < min(0.40, 0.15 + max(rise, 0) + 0.10):
                    rapport.append("⚠ %s : hauteur libre %.2f m pour sauter en x=%.2f" % (nom, libre, x0))
            elif mv == "g":
                d_g = math.hypot(x1 - x0, h1 - (h0 + 0.15))
                n_g += 1
                tps += T_GRAPPIN
                if d_g > 0.62:
                    rapport.append("✘ %s : grappin hors de portée (%.2f m) en x=%.2f" % (nom, d_g, x1))
            elif mv == "l":
                tps += T_LANCEUR
            elif mv == "v":
                tps += T_LEVIER
        rapport.append("• %s : %.1f m, ≈ %.0f s" % (nom, lon, tps))
        if nom.startswith("1."):
            L, t = lon, tps
    # hauteur libre au-dessus de chaque plateforme
    for p in piece["plateformes"]:
        xm = (p["x0"] + p["x1"]) / 2
        libre = dessus_bloquant(piece, xm, p["h"])
        if libre < 0.15 and p["sorte"] != "sol":
            rapport.append("✘ %s : %.2f m de hauteur libre (Clic = 0,15)" % (p["nom"], libre))
    return rapport, L, t

# ============================================================================ dessin
def font(sz, bold=True):
    return ImageFont.truetype("C:/Windows/Fonts/" + ("segoeuib.ttf" if bold else "segoeui.ttf"), sz)

def dessiner(piece, rapport, fichier):
    W, H = 2400, 1300
    im = Image.new("RGB", (W, H), (16, 14, 32))
    d = ImageDraw.Draw(im, "RGBA")
    xa, xb = piece["x0"] - 0.4, piece["x1"] + 0.4
    hmax = max(h for _, h in piece["plafond"]) + 0.3
    S = min((W - 120) / (xb - xa), 780 / hmax)
    def p(x, h):
        return (60 + (x - xa) * S, 940 - h * S)
    # plafond et sol
    pts = [p(x, h) for x, h in piece["plafond"]]
    d.polygon(pts + [p(piece["x1"], hmax + 2), p(piece["x0"], hmax + 2)], fill=(30, 26, 55))
    d.line(pts, fill=(150, 140, 200), width=3)
    d.rectangle([p(piece["x0"], 0), p(piece["x1"], -0.25)], fill=(70, 50, 40))
    for x in range(int(xa), int(xb) + 1):
        d.line([p(x, -0.25), p(x, -0.35)], fill=(150, 150, 190), width=2)
        d.text(p(x, -0.42), "%d" % x, font=font(16, False), fill=(150, 150, 190), anchor="mm")
    # blocs
    for b in piece["blocs"]:
        col = {"bloc": (120, 110, 150, 200), "plafond": (255, 70, 70, 200), "obstacle": (255, 150, 60, 220),
               "porte": (240, 230, 220, 255)}[b["sorte"]]
        d.rectangle([p(b["x0"], b["h1"]), p(b["x1"], b["h0"])], fill=col)
    # plateformes
    for pl in piece["plateformes"]:
        if pl["sorte"] == "sol":
            continue
        col = {"plat": (80, 230, 120), "instable": (255, 150, 30), "lanceur": (255, 60, 220), "levier": (255, 60, 220),
               "piege": (60, 200, 255), "danger": (255, 60, 60), "caisse": (200, 170, 120), "trampoline": (255, 60, 220), "rabats": (200, 170, 120)}[pl["sorte"]]
        d.line([p(pl["x0"], pl["h"]), p(pl["x1"], pl["h"])], fill=col, width=5)
    # dangers
    for (n, a, b, h) in piece["dangers"]:
        d.line([p(a, h), p(b, h)], fill=(255, 60, 60), width=4)
        d.text(p((a + b) / 2, h + 0.12), n, font=font(15), fill=(255, 110, 110), anchor="mm")
    # chemins
    for nom, (col, pts) in piece["chemins"].items():
        q = [p(x, h + 0.08) for x, h, _ in pts]
        d.line(q, fill=col, width=4)
        for (x, h, mv), qq in zip(pts, q):
            if mv in ("g", "l", "v"):
                d.ellipse([qq[0] - 6, qq[1] - 6, qq[0] + 6, qq[1] + 6], fill=col)
    for (n, x, h) in piece["grappins"]:
        X, Y = p(x, h)
        d.ellipse([X - 11, Y - 11, X + 11, Y + 11], outline=(255, 190, 30), width=4)
        d.text((X, Y - 24), n, font=font(16), fill=(255, 200, 60), anchor="mm")
    for (n, x, h) in piece["leviers"]:
        X, Y = p(x, h)
        d.rectangle([X - 7, Y - 7, X + 7, Y + 7], fill=(255, 60, 220))
        d.text((X, Y + 22), n, font=font(15), fill=(255, 120, 230), anchor="mm")
    for (n, x, h) in piece["cles"]:
        X, Y = p(x, h)
        d.regular_polygon((X, Y, 10), 4, rotation=45, fill=(90, 255, 120), outline=(0, 0, 0))
        d.text((X + 12, Y - 20), n.split(" ")[0], font=font(15), fill=(90, 255, 120))
    for (x, n) in piece["portes"]:
        X, Y = p(x, 2.4)
        d.text((X, Y - 10), "▲ " + n, font=font(15), fill=(255, 220, 160), anchor="mm")
    # cartouche
    d.text((40, 24), piece["titre"] + " — blockout 2D vérifié (rework, 26/11/2026)", font=font(34), fill=(255, 255, 255))
    d.text((40, 70), "X %.1f → %.1f m (%.1f m) · %s · couloir de jeu Y = 2,15 · traits verts = plateformes, rouges = "
           "dessous / plafonds, orange = instable, magenta = lanceur et levier" % (
               piece["x0"], piece["x1"], piece["x1"] - piece["x0"], piece["note_plafond"]),
           font=font(19, False), fill=(200, 200, 230))
    y = 1000
    for k, (nom, (col, _)) in enumerate(piece["chemins"].items()):
        d.line([(40, y + 12 + 28 * k), (90, y + 12 + 28 * k)], fill=col, width=6)
    lignes = [l for l in rapport if l.startswith("•")]
    for k, l in enumerate(lignes):
        d.text((100, y + 28 * k), l[2:], font=font(20, False), fill=(255, 255, 255))
    autres = [l for l in rapport if not l.startswith("•")] or ["✔ aucun saut impossible, aucune hauteur libre insuffisante"]
    for k, l in enumerate(autres[:9]):
        d.text((1250, y + 28 * k), l.replace("✔", "OK").replace("✘", "ERREUR").replace("⚠", "ATTENTION"),
               font=font(18, False),
               fill=(255, 120, 120) if l.startswith("✘") else (255, 200, 90) if l.startswith("⚠") else (120, 255, 150))
    im.save(fichier)

if __name__ == "__main__":
    here = os.path.dirname(os.path.abspath(__file__))
    out = os.path.normpath(os.path.join(here, "..", "..", "docs", "niveaux", "rework"))
    os.makedirs(out, exist_ok=True)
    for k, piece in enumerate(PIECES):
        rapport, L, t = verifier(piece)
        print("==", piece["titre"])
        for l in rapport:
            print("  ", l)
        dessiner(piece, rapport, os.path.join(out, "%02d-blockout-%s.png" % (k + 2, ["couloir-inferieur", "cuisine",
                                                                                     "salon", "jardin"][k])))
