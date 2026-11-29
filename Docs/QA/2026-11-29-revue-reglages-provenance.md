# Revue des réglages Unity et de la provenance imposée — 2026-11-29

Revue adversariale du changement « réglages Unity et provenance imposée » (points A3, A4, A8 et C2 de la revue de la phase 3 ; ADR-032), faite avant son commit.

## Méthode

- Workflow de quatre agents `critique-qa`, un par dimension : code de C2, réglages Unity, documentation, conformité au brief. Chacun était suivi d'un sceptique chargé de réfuter ses constats. Gravité : bloquant, important, mineur.
- Lecture seule sur le dépôt. Seuls le critique du code et son sceptique lançaient `dotnet` ; seuls ceux des réglages interrogeaient l'éditeur ouvert, en lecture seule.
- Bancs d'essai et mutations du code dans le dossier temporaire de la session, hors du dépôt.

## Résultat

27 constats : 22 confirmés, dont 16 distincts (six se recoupent d'une dimension à l'autre), et 5 réfutés. Aucun bloquant. Tous les constats confirmés sont corrigés. Après corrections : 87 tests verts hors Unity et dans l'éditeur, console sans erreur ni avertissement, runner en code 0.

| # | Gravité | Verdict | Fichier | Constat | Suite |
| --- | --- | --- | --- | --- | --- |
| C2-1 | important | confirmé | `Assets/_Project/Scripts/Data/Json/JsonDataLoader.cs` | Une liste de noms (« Sourced, Estimated ») passait la validation : Newtonsoft la combine par un OU binaire en une autre valeur, définie ou non. | Corrigé : convertisseur strict (une seule valeur définie, ni numéro ni liste), contrôle `Enum.IsDefined` dans `ValidateRequired`, tests. |
| C2-2 | mineur | confirmé | `Docs/memory/DECISIONS.md` | L'ADR disait qu'un fichier sans provenance « ne se charge plus » ; il se charge, et `GameDataCatalog.Errors` le signale. | Corrigé : ADR-032, ARCHITECTURE, DATA_SCHEMA, `data.md`, noms des tests ; l'amorce refusera un catalogue en erreur (BACKLOG P2 n°5). |
| C2-3 | mineur | confirmé | `Assets/_Project/Scripts/Data/GameDataCatalog.cs` | Le signalement au chargement n'était testé que pour les profils d'achat. | Corrigé : tests de chargement pour les cinq dossiers de `Data/`. |
| C2-4 | mineur | confirmé | `Assets/_Project/Tests/EditMode/DataFiles/DataValidationTests.cs` | Le test du statut chiffré ne vérifiait que le nom du fichier dans le message. | Corrigé : il vérifie le chemin `provenance.status`. |
| C2-5 | mineur | confirmé | `Assets/_Project/Scripts/Sim/Core/Common/Provenance.cs` | Un `"status": "Unknown"` écrit donnait « statut de provenance manquant ». | Corrigé : « statut de provenance manquant ou Unknown ». |
| C2-6 | mineur | confirmé | `Assets/_Project/Scripts/Sim/Core/Careers/ClubProfile.cs` | Antérieur au changement : NaN passait les ratios de `ClubProfile`, `ModeAProfile` et `TeamDna`. | Corrigé : NaN refusé, avec un test. |
| C2-7 | mineur | confirmé | `Docs/DATA_SCHEMA.md` | La provenance était dite obligatoire pour tout fichier, `NamePack` compris, qui n'en a pas. | Corrigé : fichiers de `Data/` seulement ; packs en phase 4 (BACKLOG P0 n°3). |
| C2-8 | mineur | confirmé | `Assets/_Project/Tests/EditMode/DataFiles/DataValidationTests.cs` | Dossier temporaire commun à Unity et à dotnet, nettoyage qui pouvait masquer le verdict. | Corrigé : un dossier par processus et par test, nettoyage qui n'échoue pas. |
| A4-1 | important | confirmé | `Docs/memory/DECISIONS.md` | La page Diagnostics n'affiche son menu que pour un projet lié à Unity Cloud : aucune interface ne montrait l'option ici. | Corrigé : ADR-032 et JOURNAL. La valeur 0 est gardée, écart assumé : sens protecteur, aucune licence contournée. |
| A4-2 | mineur | confirmé | `Docs/memory/ARCHITECTURE.md` | L'absence de réglage des statistiques matérielles était attribuée à la licence Personal ; elle vaut pour toute licence. | Corrigé partout : « aucune interface dans l'éditeur 6000.3, quelle que soit la licence ». |
| A4-3 | mineur | réfuté | `Docs/memory/DECISIONS.md` | Un profil de build pourrait réactiver les diagnostics. | — |
| A8-1 | mineur | confirmé | `Docs/CHANGELOG.md` | « Fenêtre de 1920 × 1080 » laissait croire à un démarrage en fenêtré. | Corrigé : CHANGELOG, STATUS, Suite de A8. |
| A8-2 | mineur | confirmé | `Docs/memory/DECISIONS.md` | Le dossier des sauvegardes dépend aussi de `productName`. | Corrigé : ADR-032. |
| DOC-1 | mineur | confirmé | `Docs/memory/DECISIONS.md` | L'envoi des statistiques matérielles était donné pour un fait, sans mesure. | Corrigé : « sans mesure » partout. |
| DOC-2 | important | confirmé | `Docs/memory/DECISIONS.md` | Recoupe C2-2. | Voir C2-2. |
| DOC-3 | mineur | confirmé | `Docs/memory/ARCHITECTURE.md` | Le tableau des assemblies annonçait 60 tests. | Corrigé : 87. |
| DOC-4 | mineur | confirmé | `Docs/BACKLOG.md` | Recoupe A4-2. | Voir A4-2. |
| DOC-5 | mineur | réfuté | `Docs/STATUS.md` | « 43 dépendances à élaguer » viserait tout le manifeste. | — |
| DOC-6 | mineur | confirmé | `Docs/memory/ARCHITECTURE.md` | En-tête arrêté à l'ADR-029. | Corrigé. |
| DOC-7 | mineur | confirmé | `Docs/memory/DECISIONS.md` | Contexte de l'ADR : un fichier sans provenance avait une provenance nulle, pas `Sourced`. | Corrigé. |
| DOC-8 | mineur | confirmé | `Docs/memory/DECISIONS.md` | Recoupe A8-2. | Voir A8-2. |
| DOC-9 | mineur | confirmé | `Docs/DATA_SCHEMA.md` | Recoupe C2-7. | Voir C2-7. |
| DOC-10 | mineur | réfuté | `Docs/memory/DECISIONS.md` | Recoupe A4-3. | — |
| F1 | important | confirmé | `Docs/memory/DECISIONS.md` | Recoupe A4-2 : le motif écrit (la licence) était faux. | Voir A4-2. |
| F2 | mineur | confirmé | `Docs/memory/DECISIONS.md` | Recoupe DOC-1. | Voir DOC-1. |
| F3 | mineur | réfuté | `Assets/_Project/Tests/EditMode/DataFiles/DataValidationTests.cs` | Les tests copient une règle réelle `Unverified`, contre `sim.md`. | — |
| F4 | mineur | réfuté | `Docs/STATUS.md` | « Reportés » resterait écrit pour des points faits. | — |

## Constats réfutés

- **A4-3, DOC-10** : sans identifiant Unity Cloud, le menu Diagnostics des profils de build est masqué (« Diagnostics Data Disabled (Requires linking to Cloud Project) »), et les profils locaux suivent la valeur du projet. Réactiver les diagnostics exigerait de lier le projet, ce que l'ADR-027 exclut.
- **DOC-5** : « élaguer » renvoie à BACKLOG P1 n°13, qui garde les dépendances des packages conservés.
- **F3** : la règle copiée ne sert que d'échafaudage au catalogue ; aucun test n'affirme une valeur historique.
- **F4** : la puce de STATUS raconte la revue de la phase 3 ; la suivante dit les points faits.

## Non vérifié

- Ce qu'un build Windows envoie réellement à Unity (statistiques matérielles, diagnostics) : il faudrait une capture réseau d'un build (BACKLOG P1 n°13).
- Extensions Android et iOS, absentes de cette installation : une case pour les statistiques matérielles, et sa condition de licence.
- Pourquoi le getter `EngineDiagnosticsSettings.enabled` rendait faux avant le changement : code natif.
- Lien entre `Analytics.deviceStatsEnabled`, API du module Unity Analytics retiré, et les statistiques matérielles.
- Taille de la fenêtre obtenue par Alt+Entrée dans un build.
- `templateDefaultScene` (Player Settings) pointe encore vers la scène d'exemple supprimée ; effet seulement si le projet sert de modèle (BACKLOG, dette).
- Propriété du domaine `esportmanager.com`, que suppose l'identifiant en DNS inversé.
- Lancement par leur nom, dans le Test Runner d'Unity, des cas `TestCaseSource` dont le nom contient un type de délégué : seule l'exécution complète est attestée.

## Incidents

- Le workflow, environ 2,5 millions de jetons, a atteint la limite de la fenêtre de 5 h du plan Pro. Il s'est mis en pause jusqu'à la remise à zéro, puis a relancé trois agents.
- Un sceptique a fait planter l'éditeur en mode batch (assertion Mono pendant une réflexion). Il l'a rouvert depuis l'onglet du Terminal ; `git status` et les sommes SHA-1 des fichiers suivis sont restés identiques.
