# Robotique visuelle (0.20.0) : liste de tests en jeu

Interrupteur : `ksp1_servos` dans `animations.json` (vrai par défaut ; faux = les servos ne bougent pas, comme 0.19.0).
Ligne du log : `[KSP1PartMod] anim: <pièce> servo '<transform>' (<mouvement>): found, n of m attach node(s) found, target x`.

**À savoir** : c'est une image, pas une mécanique. KSP2 ne peut pas déplacer les pièces attachées : un servo qui porte une pièce
reste à sa position de repos et n'a pas de bouton.

1. VAB, une charnière Breaking Ground (`hinge_01`) seule : bouton « Move hinge » dans le PAM. Elle doit pivoter autour du bon axe
   (le principal point à vérifier : `mainAxis`). « Reset hinge » la ramène.
2. `hinge_03` : elle va à 90° (son `targetAngle`).
3. Un piston (`piston_01`) : il s'allonge d'environ 1,6 m le long de sa tige, sans partir de travers.
4. Un rotor (`rotor_01`) : « Start rotor » le fait tourner, « Stop rotor » l'arrête à sa position.
5. Attacher une pièce au bout d'une charnière : le bouton disparaît et la charnière revient au repos (ligne `locked at rest`).
6. En vol : mêmes boutons, groupe d'action « Toggle hinge/piston/rotor ». Surveiller : le vaisseau tressaute-t-il quand une
   pièce à servo bouge (colliders) ? Poser sur un rotor ?
7. Sauvegarder avec un servo déployé, recharger : il revient déployé.
8. Les charnières BDB (LRV, rampe LTV, ferme ATM de Skylab) : bon axe, bonne amplitude.
9. Aucune exception avec un cadre `KSP1PartMod` dans `Player.log`.

Hors périmètre : mouvement des pièces attachées, contrôleur KAL, consommation d'électricité, forces et frein des rotors.
