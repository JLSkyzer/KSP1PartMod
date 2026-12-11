# Découpleurs Bluedog_DB (0.22.0) : liste de tests en jeu

Interrupteur : `ksp1_bdb_decouplers` dans `animations.json` (vrai par défaut ; faux = ces pièces ne se détachent pas, comme 0.21.0).
Ligne du log : `[KSP1PartMod] native: BDB decouplers: 8 part(s) got Module_Decouple ...`.

1. VAB : une fusée avec `bluedog_RadialDecoupler_Medium` ou `_Mini` et un propulseur d'appoint dessus : le découpleur doit
   apparaître dans l'étagement avec l'icône radiale.
2. En vol, étager : le découpleur se sépare du corps central **avec** son propulseur, éjecté sur le côté.
3. Les découpleurs Castor (`bluedog_Castor_RadialDecoupler`, `bluedog_atlas_castor4a_decoupler`) et Atlas V
   (`bluedog_AtlasV_HLVdecoupler`, `bluedog_AtlasV_SRMDecoupler`) : même chose. Pour le SRM, le tout se sépare du corps central.
4. `bluedog_Saturn_S4B_Ullage` (petit moteur de tassement) : se détache à son étage ou par son bouton.
5. `bluedog_GeminiB_AdapterModule` : se sépare de la pièce au-dessus (nœud du haut).
6. Une pince de lancement : elle a maintenant un étage de découplage (voir la liste des pinces).
7. Un vaisseau enregistré avant la 0.22.0 avec un de ces découpleurs : se charge sans erreur, le découplage apparaît après
   reconstruction au VAB.
8. Aucune exception avec un cadre `KSP1PartMod` dans `Player.log`.

Hors périmètre : découplage automatique après combustion, caches et panneaux largables de BDB, largage automatique des jupes.
