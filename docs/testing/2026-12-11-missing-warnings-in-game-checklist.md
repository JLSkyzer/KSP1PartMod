# Avertissements de fonctions manquantes (0.21.0) : liste de tests en jeu

Interrupteur : `ksp1_missing_warnings` dans `animations.json` (vrai par défaut ; faux = titres et descriptions tels que Redux les fait).
Lignes du log : `[KSP1PartMod] warnings: armed`, puis `warnings: n part(s) marked, m of them decorative; unlisted module(s), never shown: ...`
(attendu d'après les cfg : environ 198 pièces, 15 décoratives, aucun module inconnu).

1. Au VAB (ou dans le R&D), une pièce avec laboratoire (`Large Crewed Lab`, ou `bluedog` équivalent) : son nom finit par ` (!)`.
2. Dans son infobulle, la description commence par une ligne **rouge** « Non reproduit : Laboratoire de recherche. ».
   À vérifier : que la couleur s'affiche, et pas le texte brut `<color=...>`.
3. Une pièce décorative (`externalCommandSeat`, échelle télescopique) : la ligne dit « Pièce décorative, non reproduit : … ».
4. Un réservoir ou un moteur ordinaire : aucune marque, description inchangée.
5. Une charnière Breaking Ground : « Robotique : visuelle seulement, … ».
6. Une pièce avec plusieurs manques : au plus quatre, puis « et n autre(s) ».
7. Aucune exception avec un cadre `KSP1PartMod` dans `Player.log`.

Hors périmètre : les pièces qui n'ont pas de module (aucune marque, même si KSP1 leur donnait un comportement par un autre moyen).
