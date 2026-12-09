# IoT Siege - Bilan de la contribution Member 4

**Périmètre : 3D, effets visuels et handoff UI**
**Date : 9 décembre 2026 | Branche : `develop` | Dernier commit : `13b62bb`**

## Résumé pour l'équipe

La base visuelle Member 4 est prête dans le dépôt partagé : modèles 3D pour l'AR et le gameplay, cinq prefabs de placement Unity, effets visuels, galerie de présentation et maquettes d'interface. La galerie Unity affiche les 15 modèles importés. Les prochaines étapes dépendent de l'intégration des ancres partagées par Member 3 et de la connexion de l'interface à l'état réel du jeu par Member 5.

## Livrables

### Modèles AR - 5 objets

- Routeur, caméra IP, prise connectée, enceinte connectée et forteresse « Port House ».
- Sources GLB, manifeste de dimensions et axes, et cinq prefabs glisser-déposer dans `unity/Assets/Prefabs/Member4_AR/`.
- Le menu Unity **IoT Siege > Build Member 4 AR Prefabs** reconstruit les prefabs après import des modèles.

### Modèles gameplay et effets - 10 objets

Scout Drone, Drone Swarm, Sapper Bot, Shield Dome, Firewall Wall, Ghost Reveal, Hidden Clock, Hidden Plant, Hidden Book et Captured Flag VFX. Ils sont rangés dans `unity/Assets/Models/Member4_Visuals/` et illustrés dans la galerie Unity.

### Handoff UI - 9 écrans

Les neuf artboards SVG mobiles couvrent le placement, le choix d'une cachette, l'inspecteur d'appareil, la reconnaissance, les cartes d'attaque, la défense, le rapport de match, la victoire et la défaite. `screen_contract.json` indique quelles données et quels états l'interface doit recevoir. Ces fichiers définissent le visuel et les liaisons attendues ; ils ne sont pas une interface Unity interactive déjà connectée au serveur.

## Vérifications effectuées

- Le projet est configuré pour Unity `6000.0.85f2`. Utiliser cette version dans Unity Hub.
- La galerie `Member4_Visual_Showcase` s'ouvre et montre les 15 modèles.
- Le générateur Unity a confirmé la création ou mise à jour de **5/5 prefabs AR**.
- Le verrouillage des paquets Unity a été synchronisé et poussé avec le commit `13b62bb`. L'erreur « Project has invalid dependencies » rencontrée avec Unity 6.6 n'apparaît plus dans la version prévue.
- La Console affiche encore deux avertissements URP liés à des types PathTracing manquants dans `UniversalRenderPipelineGlobalSettings`. Ils n'empêchent pas l'affichage de la galerie ; ils restent à revoir lors de la préparation d'un build final.
- Aucun APK/IPA ni test de synchronisation sur deux téléphones n'a été réalisé dans cette contribution.

## Suite d'intégration par membre

**Member 3 - AR :** placer les cinq prefabs sous l'ancre de salle partagée, régler l'échelle et l'orientation sur la surface réelle, puis vérifier que les deux téléphones affichent le même objet au même endroit.

**Member 5 - UI :** ouvrir `docs/member4-3d-ui/UI/preview.html`, implémenter les écrans dans Unity Canvas et relier crédits, santé, phases, cartes, rapports et résultats aux vraies données du jeu/serveur. Les exemples dans les maquettes ne sont pas des résultats de scan réels.

**Member 2 - données :** fournir les résultats de scan, re-scan et match que l'interface doit afficher.

**Équipe - démo :** enregistrer la démonstration à deux appareils après intégration des ancres, de l'état du jeu et de la synchronisation réseau.

## Message oral prêt à partager

> Ma partie Member 4 fournit les modèles 3D et effets visuels, cinq prefabs AR prêts à être placés, ainsi que neuf maquettes UI avec leur contrat de données. La galerie des 15 modèles est visible dans Unity 6.0.0.85f2 et le dépôt `develop` contient les livrables. Member 3 doit maintenant connecter et calibrer les prefabs sur l'ancre partagée ; Member 5 doit relier les écrans aux données réelles du jeu. La démo à deux téléphones viendra après ces intégrations.

## Fichiers utiles

- `unity/Assets/AR/README.md` - placement AR et responsabilités de Member 3.
- `unity/Assets/UI/README.md` - écrans et handoff vers Member 5.
- `docs/member4-3d-ui/INTEGRATION_CHECKLIST.md` - checklist et plan de capture de démo.
- `docs/member4-3d-ui/UI/screen_contract.json` - données, actions et états par écran.
- GitHub : `https://github.com/HindSAA/IoT-Siege/tree/develop`.
