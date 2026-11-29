---
paths:
  - "Assets/**"
  - "Packages/**"
  - "ProjectSettings/**"
---

# Règles Unity

- Éditeur : Unity 6.3 LTS (6000.3.29f1) dans `D:\Unity\Editors`. Projet : la racine du dépôt (`D:\JEUX\CLAUDE`). Rendu URP, espace colorimétrique linéaire, sérialisation texte, fichiers meta visibles.
- Skills du plugin d'abord (`unity:unity-cli`, `unity:unity-package-management`, `unity:ui-uitk`…). Avant toute action sur une scène ou un asset : `unity status --project-path D:\JEUX\CLAUDE` ; si l'éditeur est prêt, agir par `unity command … --caller plugin --skill <skill>` (dont `script eval`), jamais par édition du YAML.
- Packages : seulement par le skill de packages (`package add` dans l'éditeur ouvert, ou son script C# en batch). Jamais d'édition manuelle de `Packages/manifest.json`. Pas d'Asset Store. Packages requis : `com.unity.nuget.newtonsoft-json` (pour `EM.Data`), `com.unity.test-framework`, `com.unity.pipeline` (pilotage par la CLI).
- Code dans `Assets/_Project/Scripts/<Module>` avec une Assembly Definition par module (`EM.Sim.Core`, `EM.Sim.Games.CounterStrike`, `EM.Data`, `EM.Game`, `EM.UI`, `EM.DebugTools`, `EM.Editor`) et l'espace de noms correspondant. Un `MonoBehaviour` par fichier, nommé comme sa classe. Unity ne compile pas une Assembly Definition sans script : garder le fichier repère tant qu'elle est vide. Dans `EM.Editor`, `Editor` désigne l'espace de noms : écrire `UnityEditor.Editor` en entier.
- Chaque fichier ajouté sous `Assets/` est commité avec son `.meta`. `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `obj/`, `Build/` ne sont jamais commités.
- Binaires en Git LFS (`.gitattributes`) : png, psd, wav, ogg, fbx, glb, et les autres formats lourds qui arriveront.
- Mode sans échec (erreur de compilation) : `unity status` liste les erreurs ; on corrige le C#, on ne contourne pas.
- Un appel qui échoue ou expire (éditeur qui ne devient pas prêt, connexion perdue) se signale à l'utilisateur ; pas de boucle de nouvelles tentatives, pas de bascule vers un autre éditeur.
- `unity test` refuse un projet ouvert dans un éditeur : ne ferme jamais l'éditeur de l'utilisateur pour faire de la place ; utilise alors le Test Runner de l'éditeur ouvert.
- Scènes : `Assets/_Project/Scenes/` (`Boot`, `MainMenu`, `Game`), créées et modifiées dans l'éditeur.
