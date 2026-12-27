# Rapport de contribution — Member 4

- **Rôle :** 3D, effets visuels et interface visuelle
- **Date :** 22 décembre 2026
- **Branche livrée :** `develop` — commit `4fbab97`

## Résumé

La contribution Member 4 fournit les modèles 3D réalistes du jeu, les prefabs AR et VFX Unity, ainsi que dix écrans UI en prefabs Canvas. L’interface a été rendue plus transparente pour laisser voir la caméra AR, les modèles de placement ont été réduits et le placement bleu partage ses coordonnées avec le serveur de match.

## Livrables 3D

### Collection de modèles

Quinze modèles réalistes sont présents dans `unity/Assets/Models/Member4_Realistic/` :

- Routeur, caméra IP, prise connectée et enceinte connectée
- Forteresse Port House
- Scout Drone, Drone Swarm et Sapper Bot
- Shield Dome et Firewall Wall
- Ghost Reveal
- Hidden Clock, Hidden Plant et Hidden Book
- Captured Flag VFX

La scène `unity/Assets/Scenes/Member4_Realistic_Game_Experience.unity` sert de présentation 3D de cette collection.

### Prefabs de placement AR

Cinq prefabs Unity sont disponibles dans `unity/Assets/Prefabs/Member4_AR/` : routeur, caméra, prise, enceinte et forteresse. Les modèles AR ont été réduits à environ 78 % de leur échelle précédente afin de mieux tenir sur une surface réelle.

La scène de développement AR `unity/Assets/AR/Scenes/AR_Dev.unity` utilise maintenant un seul `PlacementManager` et un seul `DevicePlacer`. Les prefabs routeur, caméra, prise et enceinte sont associés aux identifiants de placement du jeu.

### Effets visuels

Sept prefabs réutilisables sont rangés dans `unity/Assets/Prefabs/Member4_VFX/` :

- `Smoke_Burst`
- `Sparks_Burst`
- `Swarm_Pulse` — effet en boucle, à arrêter lorsque l’événement Drone Swarm se termine
- `Shield_Pulse`
- `Ghost_Reveal`
- `Firewall_Activation`
- `Captured_Flag_Burst`

Les six autres effets sont des bursts qui se détruisent après leur lecture.

## Livrables UI

Les dix écrans Canvas sont des prefabs Unity dans `unity/Assets/Prefabs/Member4_UI/` :

1. `01_BuildScreen`
2. `02_HideScreen`
3. `03_DeviceInspectorScreen`
4. `04_ReconScreen`
5. `05_AttackCardsScreen`
6. `06_DefensesScreen`
7. `07_MatchReportScreen`
8. `08_VictoryScreen`
9. `09_DefeatScreen`
10. `10_LobbyScreen`

Le fond plein écran est presque transparent, la grille est discrète et les panneaux restent translucides. Cela conserve les textes lisibles tout en laissant davantage voir l’image caméra. Les écrans gardent leurs rôles et noms d’objets attendus pour faciliter les connexions de Member 5. Les lignes de coordonnées ont été ajoutées à l’inspecteur, à la reconnaissance et à la cible d’attaque.

Pour les trouver dans Unity, ouvrir l’onglet **Project**, puis **Assets → Prefabs → Member4_UI**. Ils ne s’affichent pas automatiquement dans la Hierarchy tant qu’ils ne sont pas instanciés dans une scène.

## Liaison au serveur et coordonnées

- `GameServerClient` fournit la connexion WebSocket, l’authentification par code de match et la réception des états, effets et erreurs du serveur.
- Le prefab Lobby contient les champs d’adresse serveur et de code de match, ainsi que les boutons Connect et Ready. `GameServerLobbyBinder` les relie au serveur et affiche les états de connexion et de l’adversaire.
- `PlacementManager` choisit le prefab lié à l’appareil placé et envoie les positions Blue au serveur avec `device_id`, `x`, `y`, `z` et `rot_y`.
- Les écrans peuvent afficher les coordonnées des appareils présents dans l’état filtré reçu du serveur.
- Le serveur ne montre pas l’identité et la position détaillée des appareils cachés à Red avant la reconnaissance. Après le scan, Red reçoit les appareils découverts et des coordonnées anonymisées pour les objets encore cachés.

## Vérifications

- Projet ouvert avec Unity `6000.0.85f2`.
- La compilation Unity après rechargement des scripts a affiché **0 erreurs et 0 avertissements** dans la Console.
- La commande **IoT Siege → Configure Shared AR Placement** a confirmé la configuration et l’enregistrement de la scène AR.
- Les changements UI, AR et serveur ont été poussés sur `develop`.

## Limites et prochaine vérification d’équipe

Aucun build mobile ni essai en direct avec deux téléphones n’a été réalisé dans cette contribution. La validation finale doit connecter les deux équipes au même serveur et au même match, placer les appareils depuis Blue, puis lancer Scout Drone depuis Red pour vérifier l’arrivée des coordonnées sur les deux appareils.

Member 3 doit vérifier le placement sur son ancre de salle partagée si son application utilise une scène AR différente de `AR_Dev.unity`. Member 5 peut récupérer les prefabs depuis la branche `develop` et les relier à son flux UI et aux événements de jeu. Les VFX doivent être déclenchés par les événements de match correspondants.

## Liens de partage

- [Dépôt IoT Siege — branche develop](https://github.com/HindSAA/IoT-Siege/tree/develop)
- [Prefabs Canvas Member 4](https://github.com/HindSAA/IoT-Siege/tree/develop/unity/Assets/Prefabs/Member4_UI)
- [Scène de présentation 3D](https://github.com/HindSAA/IoT-Siege/blob/develop/unity/Assets/Scenes/Member4_Realistic_Game_Experience.unity)
