# RatingModel : jugement des propositions A, B, C et synthèse (2026-12-13)

Juge : critique QA. Lu en entier : `rating-A.md`, `rating-B.md` et `rating-C.md`. Vérifiés dans le dépôt : `Player.cs`, `PersonTypes.cs`, `WorldParams.cs`, `ModeAProfile.cs`, `Tournament.cs`, `EcosystemDefinition.cs`, `Provenance.cs`, `ValueChecks.cs` (`AttributeScale`), `DeterministicRng.cs`, `DecisionLog.cs`, `GameDataCatalog.cs`, `DataJsonWriter.cs`, `DataMigrator.cs`, `DataValidator.cs`, `DataValidationTests.cs`, `TestWorld.cs`, `Data/world/**`, `DATA_SCHEMA.md`, `DECISIONS.md` (ADR-015, 035 à 041), `.claude/rules/sim.md` et `data.md`, `BACKLOG.md`, `GDD.md` §9, `Research/genre/football-manager.md`. Aucun fichier du dépôt n'a été écrit. Point de départ vérifié : `dotnet test Tools/SimHarness/EM.Sim.Tests` (résultat en fin de document).

## 1. Notes

Barème de 0 à 5. Conformité : aucun nombre magique, déterminisme, `Data/` et provenance, rien de privé ni d'inventé sur un réel, attributs estimés seulement dans un complément de `UserData/`.

| Critère | A (simulation d'abord) | B (estimation d'abord) | C (calibration et frontière) |
| --- | --- | --- | --- |
| Conformité aux règles | 4 | 3 | 2 |
| Honnêteté de l'estimation | 4 | 5 | 3 |
| Simplicité et lisibilité | 4 | 2 | 2 |
| Implémentable maintenant (sans phase 5) | 4 | 4 | 3 |
| Testabilité | 5 | 4 | 5 |
| **Total (sur 25)** | **21** | **18** | **15** |

### A : erreurs et faiblesses relevées

1. **Dossier `Data/world/rules/`** (§4.1) : le chargeur lit un seul type par dossier (`GameDataCatalog.LoadBase<T>(data, folder, …)`, ligne 228). Or l'ADR-037 y prévoit aussi `ChemistryRules` et `PersonalityGenerationRules`. Si on met `RatingModel` dans ce dossier, ces deux types futurs y seront lus comme des `RatingModel` et échoueront à la lecture stricte. A cite l'ADR-037 sans voir le conflit.
2. **Syntaxe non compilable en C# 9** : `readonly struct RoleKey(PlayerRole Position, bool Igl)`, `readonly struct Estimate<T>(T Value, …)` et `sealed class RealPlayerRatingEstimator(RatingCalculator calc, IResultContext context)` sont des constructeurs primaires (C# 12). Ce n'est peut-être qu'une notation, mais prise au pied de la lettre, elle ne compile pas sous netstandard2.1 et C# 9 (`.claude/rules/sim.md`).
3. **Nombres magiques dans la méthode** : « les deux paliers les plus hauts » (§3.2, étape 2) et la familiarité par défaut `(T + 1) / 2` (§1.5) sont écrits en dur au lieu de venir de `Data/`.
4. **Confiance trop haute** : `c = Σr / (Σr + k)` tend vers 1 avec beaucoup de résultats, alors que la demi-largeur garde le plancher `σ_ind` (§3.3). La confiance affichée contredit donc l'écart individuel irréductible. Le plafond de B est le bon.
5. **Prérequis incomplet** : A demande de rendre nullables `MedianMonthlySalary` et `AnnualPrizeMoney` (exact, `WorldParams.cs` l. 114 et 117), mais oublie `SponsorMarket` (`long`, obligatoire, l. 28), qui forcerait lui aussi à inventer un montant.
6. **Lisibilité** : une base et des surcharges qui remplacent des poids ; pour lire le vecteur d'un rôle, il faut faire la fusion de tête. Cela contredit son propre principe (« ce qu'on lit est ce qui compte »).
7. **Tests qui ne prouvent rien de nouveau** : le test 27 (`DataJsonWriter.WriteEntity` refuse un réel avec des attributs) existe déjà.
8. Exact : les vecteurs du §1.3 et la couche IGL somment à 1, et les exemples chiffrés (sniper à 15, estimation 16,5 sur [15,1 ; 17,8], potentiel 17,2) se recalculent à l'identique.

### B : erreurs et faiblesses relevées

1. **Identifiant du module faux** : `"gameModuleId": "counter-strike"` (§4). Le module s'appelle `"cs"` dans tout `Data/` (`grep` : 6 fichiers) et dans `TestWorld`.
2. **Deux sources de vérité pour le niveau d'un palier** : la table de repli `tiers[].fallbackLevel` du modèle double `TierParams.AverageLevel`. B l'admet (§7) sans la retirer. Le générateur et l'estimation peuvent alors diverger.
3. **A priori `m0 = 10` pour tous** (§3, étape 6) : une recrue d'une équipe Tier 1 sans résultat commun sort à 10, soit au niveau d'un joueur d'ESEA Main. A règle ce cas par `L0`, le palier de l'équipe actuelle.
4. **Provenance d'un profil tiré** : le niveau tiré dans `N(μ, σ_tot)` puis la forme sont de la fiction, rangés en `Estimated` (exigé par `Player.ValidateRatings` pour un réel). L'étiquette « fiction » ne vit que dans les notes. C'est défendable, mais cela mêle estimation et fiction dans un seul statut, et une décision d'ADR doit le trancher explicitement.
5. **Adaptabilité dans le niveau**, sans justification : `WORLD_MODEL.md` l. 14 en fait une vitesse d'adaptation, ce qui relève de la progression. A et C l'excluent avec raison.
6. **`Rifler` calculé** comme la moyenne de quatre rôles : son vecteur n'est lisible nulle part dans le fichier.
7. **Complexité** : poids et décalages par rôle (deux formes à régler), `minWeight`, `spreadMinWeight`, planchers, `ceilingMargin`, Irwin-Hall, `n_eff`, couverture, lieu, tables par morceaux. C'est trop de paramètres sans calibration possible avant la phase 5.
8. **Test 25** : « `PublicDataRules` inchangé », un test existant qui ne prouve rien de neuf.
9. Exact : les cinq vecteurs somment à 1 ; plafond de confiance 0,629 et exemple ±1,72 / 0,585 recalculés ; `Sqrt` est bien correctement arrondi (IEEE 754) ; `GameDataCatalog` l. 38 est bien la liste des dossiers. Le dossier dédié `Data/world/rating-models/` est le bon choix (voir A n°1).

### C : erreurs et faiblesses relevées

1. **Nom de fichier ≠ identifiant** : `Data/world/rules/rating-model.json` avec `"id": "rating-model-cs"`. `GameDataCatalog.CheckEntity` (l. 403-404) le refuse (« le fichier s'appelle rating-model.json au lieu de rating-model-cs.json »).
2. **Deux types dans un même dossier** : `rating-model.json` (`RatingModel`) et `rating-estimation.json` (`RatingEstimationRules`) dans `world/rules/`. `LoadBase<T>` lit tout le dossier en un seul type, donc l'un des deux fichiers échoue à la lecture stricte.
3. **`Data/world/params/cs-2026.json` impossible en l'état** : `MedianMonthlySalary`, `AnnualPrizeMoney` et `SponsorMarket` sont des `long` obligatoires. Écrire le fichier force à inventer des montants (règle : un montant inconnu est `null`, jamais 0). C ne le voit pas.
4. **La méthode contredit un fait sourcé** : classer les équipes d'une région par points, puis remplir les paliers selon `TeamCount` (§3, étape 4), peut placer en Tier 2 une équipe qui joue en ESEA Advanced. La méthode repose aussi sur `TeamCount`, que C dit « à sourcer ». Les équipes réelles prennent en plus le haut de leur palier (biais reconnu).
5. **Boucle sans frein possible** : les profils impossibles sont « re-tirés par le générateur » sans nombre maximal d'essais. Or le leadership hors IGL est tiré à part, hors budget, et la contrainte « hors rôle » `L(IGL) ≤ Level + 0,3` le lit : un non-IGL au leadership tiré haut peut être refusé indéfiniment.
6. **Nombres magiques** : « niveaux 5, 10 et 15 » dans le validateur (§4.1) ; poids en pourcentages (somme 100) à côté d'une part en ratio (`share: 0.4`), deux unités dans un même fichier.
7. **Incertitude trop étroite** : `σ_indiv = 0,6` pour l'écart entre coéquipiers, sans source, plus étroit que celui de A (1,0) et de B (1,2).
8. **Portée** : changement de `TierParams` (`LevelSpread`), cinq critères de runner, deux fichiers de règles, `TierLevelMap`, `TeamLevel` et un outil d'export. Trop large pour une session.
9. Exact et à garder : `C22` et `C23` sont bien les numéros libres du GDD §9 (C1 à C21 existent) ; le niveau d'équipe n'est pas un second compte du collectif (ADR-037) ; le niveau prédit le moteur sans le piloter ; un test verrouille l'absence de dépendance à la nationalité ; les identifiants de paliers cités existent.

## 2. Synthèse

**Base : A.** Une seule échelle de 1 à 20, une moyenne pondérée exacte, l'IGL en couche, un budget par `Fit`, un profil type commun au générateur et à l'estimateur, et rien n'est stocké.

**Repris de B :**
- dossier dédié `Data/world/rating-models/` ;
- vecteurs complets et lisibles par rôle ;
- incertitude honnête : confiance plafonnée par l'écart individuel, `uncertain` toujours vrai pour un réel ;
- potentiel d'un réel tiré par partie dans une bande d'âge, jamais estimé comme un fait ;
- poids par statut d'appartenance et couverture « possible » (dates partielles) ;
- familiarité hors du niveau global.

**Repris de C :**
- niveau global sans malus de familiarité ; un niveau dans un rôle avec malus ;
- le niveau ne pilote pas le moteur ;
- info-bulle par contributions (`Explain`) ;
- critères de runner C22 (ancrage) et C23 (chevauchement), proposés pour la phase 5 ;
- aucune dépendance à la nationalité (test).

**Repris de B et C :** un attribut clé par rôle, avec un plancher.

**Écarté :**
- de B : l'a priori unique à 10, la table de repli des paliers, l'adaptabilité dans le niveau ;
- de C : le classement par points avec remplissage des paliers, `LevelSpread`, les paires d'attributs corrélés, la contrainte « hors rôle » ;
- de A : la base avec surcharges, le dossier `world/rules/`, la confiance qui tend vers 1.

### 2a. Projet d'ADR-042

```markdown
## ADR-042 — Niveau global (`RatingModel`) et méthode d'estimation des joueurs réels (2026-12-13, conception)
- **Contexte** : l'import Liquipedia (BACKLOG P0 n°2) a pour préalable un modèle de niveau global et sa méthode d'estimation, écrits en ADR ; un joueur réel de `Data/` sans complément doit aussi pouvoir jouer (BACKLOG P1 n°18). `PlayerRatings` existe (1 à 20) sans qu'aucun code le résume. Contraintes : `PublicDataRules` interdit tout attribut d'un réel dans `Data/` (ADR-039) ; un attribut de réel est toujours `Estimated` ; aucune statistique individuelle n'est extraite d'HLTV, et Liquipedia n'en donne pas de régulière ; aucun défaut inventé (ADR-015, ADR-035). Principe repris de Football Manager : le CA est un budget réparti selon des poids propres au poste (`Research/genre/football-manager.md`, « Pour le jeu »), mais les poids réels de FM n'ont pas pu être lus. Trois conceptions indépendantes ont été comparées le 2026-12-13.
- **Décision** (toutes les valeurs sont `Design`, dans `Data/`, à calibrer en phase 5) :
  - **Échelle** : le niveau global est un décimal de 1 à 20, sur la même échelle que les attributs, `SkillFrontier`, `TierParams.averageLevel` et `rosterSkillMin`/`rosterSkillMax` du mode A ; aucune seconde échelle.
  - **Formule** : moyenne pondérée de neuf attributs de niveau (visée, réflexes, contrôle du recul, positionnement, utilitaires, lecture du jeu, communication, AWP, leadership), avec un vecteur de poids par rôle de position (`Rifler`, `Entry`, `SecondEntry`, `Support`, `Lurker`, `Sniper`) qui liste les neuf attributs et somme à 1 ; le leadership y pèse 0. Un profil plat à x vaut x dans tout rôle ; chaque contribution s'affiche (« pourquoi 15,3 ? »).
  - **Exclus du niveau** : adaptabilité (vitesse d'apprentissage, WORLD_MODEL), endurance (fatigue), longévité (déclin), potentiel (plafond caché, que le niveau ne doit pas révéler), tempérament et personnalité (blocs protégés, souvent tirés en fiction : le niveau d'un réel ne dépend jamais d'un tirage de caractère ; ils agiront sur la variance en match, phase 5).
  - **IGL en couche** : `InGameLeader` s'ajoute à une position (le rôle principal s'il n'est pas IGL, sinon le premier rôle secondaire qui ne l'est pas, sinon la position par défaut du fichier). Vecteur d'un IGL : `(1 − part) × position + part × couche IGL`.
  - **Familiarité** : hors du niveau global. Le niveau dans un rôle vaut le niveau moins une pénalité linéaire de la familiarité, nulle au-dessus d'un seuil ; sans `roleFamiliarity`, des valeurs par défaut de `Data/` (rôle tenu, rôle voisin, autre rôle).
  - **Budget** : un niveau cible se répartit en attributs par `Fit`, un décalage additif uniforme des attributs pondérés, borné puis répété, qui atteint la cible exactement. Profils impossibles (`CheckProfile`) : un attribut au-dessus de niveau + écart maximal, un attribut pondéré en dessous de niveau − écart maximal, l'attribut clé du rôle (AWP du sniper, leadership de l'IGL…) sous niveau − marge. Un même profil type (`Typical`) sert au générateur (avec un bruit seedé, phase 5) et à l'estimation (sans bruit).
  - **Le moteur de round ne lit jamais le niveau** : il lit les attributs. Le niveau résume, génère, estime et compare ; en phase 5, les poids se recalibrent pour que le niveau prédise le moteur.
  - **Données** : type `RatingModel` (`EM.Sim.Core.Ratings`), dossier `Data/world/rating-models/`, un fichier `cs-moderne.json` de provenance `Design`, avec `validFrom` écrit (null = depuis toujours) pour qu'une ère ancienne ajoute un fichier daté. Un dossier par type : les types de règles prévus par l'ADR-037 auront chacun le leur (le chargeur lit un seul type par dossier).
  - **Méthode d'estimation d'un réel** (à implémenter avec l'import ; paramètres dans le même fichier à ce moment-là) :
    - Entrées sourcées de `Data/` : appartenances datées et leur statut, résultats des tournois (place, nombre d'équipes, circuit, date, région), rôles du profil, année de naissance. Ancre du niveau d'un palier : `TierParams.averageLevel` de `WorldParams`, seule source, la même que le générateur.
    - Résultats du joueur sur une fenêtre glissante, sous toutes ses équipes, pondérés par statut (titulaire, remplaçant, banc exclu) et par couverture certaine ou seulement possible (dates partielles) ; seuls comptent les paliers les plus hauts où il a joué.
    - Score d'un résultat : ancre du palier, plus un écart de placement dans le palier. Récence linéaire, sans fonction transcendante.
    - Rétrécissement vers le palier de l'équipe actuelle.
    - Intervalle avec un écart individuel irréductible ; la confiance plafonne sous 1 sans source individuelle, et le bloc est toujours `uncertain`.
    - Forme : `Typical` au rôle sourcé (`Rifler` sans rôle) ; adaptabilité, endurance et longévité à la valeur neutre, marquées « non estimées » ; potentiel tiré pour chaque partie dans une bande d'âge `Design` (fiction marquée, ADR-037), jamais affirmé.
    - Sans aucun résultat : refus écrit au `DecisionLog`, et un défaut `Design` de la phase 5.
  - **Où vit l'estimation** : nulle part dans un fichier versionné. Elle se recalcule à la création de partie et ne vit que dans la sauvegarde ; des `ratings` de complément (ADR-040), jugement de l'utilisateur, l'emportent. L'interface affiche « estimé », l'intervalle et aucune décimale pour un réel. Un rapport par joueur ne va que dans `UserData/reports/`.
  - **Refusé par la méthode** : toute statistique individuelle (HLTV ou autre), la nationalité, la langue, la renommée, l'audience, l'âge comme niveau, le caractère.
- **Conséquences** :
  - Code : `EM.Sim.Core.Ratings` (modèle, calcul du niveau, budget) avec ses tests ; `GameDataCatalog`, `DataValidator`, `DataJsonWriter`, `DataMigrator` connaissent le dossier ; `DATA_SCHEMA.md` décrit le type.
  - Reportés : estimateur et `Estimate<T>` (avec l'import) ; `WorldParams` des années documentées, avec des montants nullables (P1 n°9) ; écart de fiction entre coéquipiers, générateur et niveau d'équipe (phase 5) ; critères C22 et C23 au GDD (phase 5).
  - BACKLOG P0 n°2 (préalable « modèle ») et P1 n°18 (méthode des attributs) avancent ; leur branchement reste en P1 n°14.
```

### 2b. Spécification d'implémentation (cette session)

Portée : le modèle, ses données, son chargement, sa validation, le calcul du niveau, la répartition d'un niveau en attributs (`Fit`, `Typical`, `CheckProfile`) et leurs tests, sur fixtures seulement. Ni estimateur ni `Estimate<T>`. Aucune donnée réelle.

#### Fichiers C# (noyau, `noEngineReferences`, netstandard2.1, C# 9, sans `record`, sans constructeur primaire)

Dossier `Assets/_Project/Scripts/Sim/Core/Ratings/`, espace de noms `EM.Sim.Core.Ratings`. `Tools/SimHarness/EM.Sim` reprend automatiquement `Sim/**`. Les `.meta` sont générés par l'éditeur ; les commiter.

1. **`LevelAttribute.cs`**
   ```csharp
   public enum LevelAttribute { Unknown = 0, Aim = 1, Reflexes = 2, RecoilControl = 3, Positioning = 4, Utility = 5, GameSense = 6, Communication = 7, Awp = 8, Leadership = 9 }
   public static class LevelAttributes
   {
       public static IReadOnlyList<LevelAttribute> All { get; }          // Aim..Leadership, ordre de l'énumération
       public static int Index(LevelAttribute a);                         // 0..8 ; ArgumentOutOfRangeException pour Unknown
       public static double Get(PlayerRatings r, LevelAttribute a);       // switch, sans réflexion
       public static void Set(PlayerRatings r, LevelAttribute a, double value);
   }
   ```
2. **`RatingModel.cs`**
   ```csharp
   public sealed class RatingModel : IDataEntity
   {
       public int SchemaVersion { get; set; }
       public string Id { get; set; }
       public string GameModuleId { get; set; }
       [MustBeWritten] public DateTime? ValidFrom { get; set; }           // null = depuis toujours
       public List<RoleWeights> Roles { get; set; } = new List<RoleWeights>();
       public IglLayer Igl { get; set; }
       public FamiliarityRules Familiarity { get; set; }
       public ProfileRules Profile { get; set; }
       public Provenance Provenance { get; set; }
       public List<string> Validate();
   }
   public sealed class AttributeWeight { public LevelAttribute Attribute { get; set; } public double Weight { get; set; } }
   public sealed class RoleWeights { public PlayerRole Role { get; set; } public LevelAttribute KeyAttribute { get; set; } public List<AttributeWeight> Weights { get; set; } = new List<AttributeWeight>(); }
   public sealed class IglLayer { public double Share { get; set; } public PlayerRole DefaultPosition { get; set; } public LevelAttribute KeyAttribute { get; set; } public List<AttributeWeight> Weights { get; set; } = new List<AttributeWeight>(); }
   public sealed class FamiliarityRules { public double FullFamiliarity { get; set; } public double MaxPenalty { get; set; } public double HeldRoleDefault { get; set; } public double RelatedRoleDefault { get; set; } public double OtherRoleDefault { get; set; } public List<PlayerRole> RelatedRoles { get; set; } = new List<PlayerRole>(); }
   public sealed class ProfileRules { public double MaxSpread { get; set; } public double KeyAttributeMaxBelow { get; set; } public double TypicalTilt { get; set; } }
   ```
   `Validate()` : seule constante, la tolérance numérique `private const double WeightSumTolerance = 1e-9;`, comme `ModeAProfile.ShareTolerance`. Les messages entre guillemets sont exacts, et les tests les visent.
   - `Id` et `GameModuleId` requis (`ValueChecks.Required`).
   - Rôles de position : toutes les valeurs de `PlayerRole` sauf `Unknown` et `InGameLeader`, énumérées dans l'ordre de l'énumération. Chacun est présent exactement une fois : « rôle X manquant », « rôle X en double ». « rôle InGameLeader : c'est la couche igl » ; « rôle manquant ou Unknown ».
   - Chaque vecteur, rôle ou couche IGL :
     - les neuf attributs, chacun une fois : « <rôle> : attribut X manquant », « … en double », « … attribut manquant ou Unknown » ;
     - poids fini et ≥ 0 : « <rôle> : poids de X négatif ou invalide » ;
     - somme égale à 1 à la tolérance près : « <rôle> : les poids ne font pas 1 ».
     
     `<rôle>` vaut le nom du rôle, ou « couche igl ».
   - Dans un rôle, poids du leadership nul : « <rôle> : le leadership ne pèse que dans la couche igl ».
   - Attribut clé défini, de poids > 0 dans son vecteur : « <rôle> : attribut clé sans poids ».
   - Couche IGL : non nulle (« couche igl manquante ») ; `0 < Share < 1` (« couche igl : part hors de ]0, 1[ ») ; leadership > 0 (« couche igl : le leadership n'y pèse pas ») ; `DefaultPosition` est un rôle de position (« couche igl : position par défaut invalide »).
   - Familiarité : non nulle ; `FullFamiliarity` dans ]1, 20] ; `MaxPenalty` fini et ≥ 0 ; les trois valeurs par défaut par `AttributeScale.Check` ; `RelatedRoles` ne contient que des rôles de position, sans doublon.
   - Profil : non nul ; `0 < MaxSpread ≤ AttributeScale.Max − AttributeScale.Min` ; `0 ≤ KeyAttributeMaxBelow ≤ MaxSpread` ; `TypicalTilt` fini et ≥ 0.
   - `errors.AddRange(Provenance.ValidateRequired(Provenance))`.
3. **`RoleKey.cs`**
   ```csharp
   public readonly struct RoleKey : IEquatable<RoleKey>
   {
       public RoleKey(PlayerRole position, bool isIgl);
       public PlayerRole Position { get; }
       public bool IsIgl { get; }
       public static RoleKey From(PlayerProfile profile, RatingModel model);
   }
   ```
   `From` :
   - profil null ou sans rôle : `(model.Igl.DefaultPosition, false)` ;
   - `IsIgl` vrai si un rôle vaut `InGameLeader` ;
   - position = le rôle principal s'il n'est pas IGL, sinon le premier rôle secondaire non IGL dans l'ordre de la liste, sinon `DefaultPosition`.
4. **`AttributeVector.cs`** : `public sealed class AttributeVector`
   - `double this[LevelAttribute a] { get; set; }`, tableau interne de 9 cases dans l'ordre de `LevelAttributes.All` ;
   - `static AttributeVector From(PlayerRatings r)`, `static AttributeVector Flat(double v)` ;
   - `void ApplyTo(PlayerRatings r)` : n'écrit que les neuf attributs ;
   - `AttributeVector Clone()`.
5. **`RatingCalculator.cs`**
   ```csharp
   public sealed class RatingCalculator
   {
       public RatingCalculator(RatingModel model);                  // ArgumentNullException ; ArgumentException (erreurs jointes) si Validate() échoue ; précalcule les 12 vecteurs résolus
       public RatingModel Model { get; }
       public IReadOnlyList<double> Weights(RoleKey key);           // 9 poids résolus, ordre de l'énumération
       public double Level(AttributeVector x, RoleKey key);         // somme dans l'ordre fixe, sans malus
       public LevelBreakdown Explain(AttributeVector x, RoleKey key, DecisionLog log = null); // une entrée « Niveau » si log != null
       public double Familiarity(PlayerRatings r, PlayerProfile profile, PlayerRole role);    // valeur écrite, sinon défaut
       public double FamiliarityPenalty(double familiarity);        // MaxPenalty × max(0, (T − f) / (T − 1))
       public double LevelInRole(PlayerRatings r, PlayerProfile profile, RoleKey key);      // Level − pénalité ; IGL : (1 − part)·pen(position) + part·pen(InGameLeader)
       public double? Overall(Player player, DateTime date);        // null sans instantané ; Level(From(RatingsAt(date)), RoleKey.From(Profile))
   }
   public sealed class LevelContribution { public LevelAttribute Attribute { get; } public double Value { get; } public double Weight { get; } public double Points { get; } }
   public sealed class LevelBreakdown { public RoleKey Key { get; } public double Level { get; } public IReadOnlyList<LevelContribution> Contributions { get; } }
   ```
   - Défauts de familiarité, quand `RoleFamiliarity` ne contient pas le rôle :
     - rôle tenu, principal ou secondaire, ou bien profil absent et rôle égal à `DefaultPosition` : `HeldRoleDefault` ;
     - sinon, rôle de `RelatedRoles` alors que le profil tient un rôle de `RelatedRoles` : `RelatedRoleDefault` ;
     - sinon : `OtherRoleDefault`.
   - Message du journal : technique, en `CultureInfo.InvariantCulture`, comme `RecruitIntegration`.
6. **`AttributeBudget.cs`**
   ```csharp
   public sealed class AttributeBudget
   {
       public AttributeBudget(RatingCalculator calculator);
       public AttributeVector Fit(AttributeVector raw, RoleKey key, double target);   // ArgumentOutOfRangeException hors [1, 20] ; ne modifie pas raw
       public AttributeVector Typical(RoleKey key, double level);                      // Fit(R + tilt × (w_i / w̄ − 1)) ; poids nul : R − tilt
       public List<string> CheckProfile(AttributeVector x, RoleKey key);               // messages sans aucune valeur chiffrée
   }
   ```
   - Bornes : un attribut pondéré est dans `[max(1, R − D), min(20, R + D)]`, un attribut de poids nul dans `[1, min(20, R + D)]`.
   - `Fit` :
     - borner chaque attribut ;
     - écart `d = R − Σ w x` ;
     - décaler de `d / Σ_libres w` les attributs pondérés libres, c'est-à-dire ceux qui ne butent pas dans le sens de `d` ;
     - borner, puis recommencer, au plus (nombre d'attributs pondérés + 1) fois (borne structurelle, pas un paramètre) ;
     - les poids nuls ne sont que bornés.
     
     Terminaison : le signe de `d` ne change jamais, et chaque tour atteint la cible ou fige au moins un attribut.
   - `CheckProfile`, avec `R = Level(x, key)` :
     - « X au-dessus de l'écart maximal » ;
     - « X pondéré sous l'écart maximal » ;
     - « attribut clé X trop bas » : sous `R − KeyAttributeMaxBelow`. L'attribut clé d'un IGL est celui de la couche.
     
     Les messages ne citent que des noms d'attributs : ils pourront aller dans `PackIssues` pour un complément sans révéler de valeur privée (règle de l'ADR-040).

#### Données : `Data/world/rating-models/cs-moderne.json` (contenu complet proposé)

```json
{
  "schemaVersion": 1,
  "id": "cs-moderne",
  "gameModuleId": "cs",
  "validFrom": null,
  "roles": [
    { "role": "Rifler", "keyAttribute": "Aim", "weights": [
      { "attribute": "Aim", "weight": 0.22 }, { "attribute": "Reflexes", "weight": 0.14 }, { "attribute": "RecoilControl", "weight": 0.12 },
      { "attribute": "Positioning", "weight": 0.14 }, { "attribute": "Utility", "weight": 0.12 }, { "attribute": "GameSense", "weight": 0.16 },
      { "attribute": "Communication", "weight": 0.1 }, { "attribute": "Awp", "weight": 0 }, { "attribute": "Leadership", "weight": 0 } ] },
    { "role": "Entry", "keyAttribute": "Reflexes", "weights": [
      { "attribute": "Aim", "weight": 0.22 }, { "attribute": "Reflexes", "weight": 0.2 }, { "attribute": "RecoilControl", "weight": 0.12 },
      { "attribute": "Positioning", "weight": 0.12 }, { "attribute": "Utility", "weight": 0.08 }, { "attribute": "GameSense", "weight": 0.16 },
      { "attribute": "Communication", "weight": 0.1 }, { "attribute": "Awp", "weight": 0 }, { "attribute": "Leadership", "weight": 0 } ] },
    { "role": "SecondEntry", "keyAttribute": "Aim", "weights": [
      { "attribute": "Aim", "weight": 0.24 }, { "attribute": "Reflexes", "weight": 0.14 }, { "attribute": "RecoilControl", "weight": 0.12 },
      { "attribute": "Positioning", "weight": 0.14 }, { "attribute": "Utility", "weight": 0.1 }, { "attribute": "GameSense", "weight": 0.16 },
      { "attribute": "Communication", "weight": 0.1 }, { "attribute": "Awp", "weight": 0 }, { "attribute": "Leadership", "weight": 0 } ] },
    { "role": "Support", "keyAttribute": "Utility", "weights": [
      { "attribute": "Aim", "weight": 0.17 }, { "attribute": "Reflexes", "weight": 0.11 }, { "attribute": "RecoilControl", "weight": 0.12 },
      { "attribute": "Positioning", "weight": 0.14 }, { "attribute": "Utility", "weight": 0.2 }, { "attribute": "GameSense", "weight": 0.16 },
      { "attribute": "Communication", "weight": 0.1 }, { "attribute": "Awp", "weight": 0 }, { "attribute": "Leadership", "weight": 0 } ] },
    { "role": "Lurker", "keyAttribute": "Positioning", "weights": [
      { "attribute": "Aim", "weight": 0.22 }, { "attribute": "Reflexes", "weight": 0.12 }, { "attribute": "RecoilControl", "weight": 0.12 },
      { "attribute": "Positioning", "weight": 0.2 }, { "attribute": "Utility", "weight": 0.08 }, { "attribute": "GameSense", "weight": 0.2 },
      { "attribute": "Communication", "weight": 0.06 }, { "attribute": "Awp", "weight": 0 }, { "attribute": "Leadership", "weight": 0 } ] },
    { "role": "Sniper", "keyAttribute": "Awp", "weights": [
      { "attribute": "Aim", "weight": 0.1 }, { "attribute": "Reflexes", "weight": 0.14 }, { "attribute": "RecoilControl", "weight": 0.04 },
      { "attribute": "Positioning", "weight": 0.14 }, { "attribute": "Utility", "weight": 0.06 }, { "attribute": "GameSense", "weight": 0.16 },
      { "attribute": "Communication", "weight": 0.06 }, { "attribute": "Awp", "weight": 0.3 }, { "attribute": "Leadership", "weight": 0 } ] }
  ],
  "igl": {
    "share": 0.35,
    "defaultPosition": "Rifler",
    "keyAttribute": "Leadership",
    "weights": [
      { "attribute": "Aim", "weight": 0 }, { "attribute": "Reflexes", "weight": 0 }, { "attribute": "RecoilControl", "weight": 0 },
      { "attribute": "Positioning", "weight": 0 }, { "attribute": "Utility", "weight": 0.1 }, { "attribute": "GameSense", "weight": 0.25 },
      { "attribute": "Communication", "weight": 0.2 }, { "attribute": "Awp", "weight": 0 }, { "attribute": "Leadership", "weight": 0.45 } ]
  },
  "familiarity": {
    "fullFamiliarity": 15,
    "maxPenalty": 3,
    "heldRoleDefault": 15,
    "relatedRoleDefault": 8,
    "otherRoleDefault": 1,
    "relatedRoles": [ "Rifler", "Entry", "SecondEntry", "Support", "Lurker" ]
  },
  "profile": { "maxSpread": 6, "keyAttributeMaxBelow": 1, "typicalTilt": 2 },
  "provenance": {
    "status": "Design",
    "sources": [ "Research/genre/football-manager.md, section « Pour le jeu » (le CA comme budget, réparti selon des poids propres au poste)" ],
    "notes": "Modèle de niveau global (ADR-042) : moyenne pondérée de neuf attributs par rôle de position, couche IGL, pénalité de familiarité, règles du budget d'attributs. Poids pensés pour Counter-Strike 2 ; une ère antérieure ajoutera un fichier daté et celui-ci prendra une date. Aucune valeur historique : la pondération réelle de Football Manager n'a pas pu être lue (question ouverte du même fichier). Choix de jeu, à recalibrer en phase 5 contre le moteur de round."
  }
}
```

Le validateur recalcule les sommes ; toutes valent 1 (vérifié à la main).

Profils types calculés pour contrôle (R = 15, τ = 2) : sniper AWP 17,0, leadership 13 ; IGL et support, leadership ≈ 15,3 ; IGL et sniper, leadership ≈ 15,3 et AWP ≈ 16,0. Tous passent `CheckProfile`.

#### Lecture et validation (`EM.Data`)

- `GameDataCatalog.cs` :
  - ajouter `"world/rating-models"` à `BaseFolders` ;
  - ajouter `public List<RatingModel> RatingModels { get; private set; }` ;
  - dans `Load`, après `WorldParams` : `catalog.RatingModels = catalog.LoadBase<RatingModel>(data, "world/rating-models", "modèle de niveau");` ;
  - ajouter `public RatingModel RatingModelAt(string gameModuleId, DateTime date)` : parmi les modèles du module dont `ValidFrom` est null ou ≤ `date`, celui au plus grand `ValidFrom` (null le plus petit) ; null si aucun. Parcours de la liste dans l'ordre et comparaisons strictes.
- `DataValidator.cs` : `run.RatingModelPeriods()`, sur le modèle de `WorldParamsYears`. Clé `module|validFrom`, null écrit « depuis toujours ». Un doublon donne dans `Errors` : « modèle de niveau <id> : le jeu <module> a déjà un modèle en vigueur à la même date (<premier id>) ».
- `DataJsonWriter.cs` : `{ typeof(RatingModel), "world/rating-models" }` dans `DataFolders`.
- `DataMigrator.cs` : `"world/rating-models"` dans `DataFolders`. Aucune transformation : le type naît en version 1.
- Schéma version 1 strict : `validFrom` est `[MustBeWritten]` ; les nombres non nullables sont exigés par `FieldPresence` ; les énumérations sont lues par nom, `Unknown` refusé à la lecture. Pas de migration : aucun fichier n'existe, et un pack ne contient jamais ce type.
- `RatingModel` n'a pas d'origine, donc `PublicDataRules` ne s'applique pas ; il ne décrit aucune personne.

#### Tests NUnit (Unity en 3.5 : `Is.EqualTo(x).Within(e)`, `Has.Member`, `errors.Any(...)` ; ni `Is.AnyOf`, ni `Does.Contain` sur une non-chaîne)

Fixture `Assets/_Project/Tests/EditMode/Fixtures/TestRatings.cs` :
- `TestRatings.Model()` : poids dyadiques, exacts en binaire. `Rifler` : Aim 0,25 ; Reflexes, RecoilControl, Positioning, Utility, GameSense et Communication à 0,125 ; Awp et Leadership à 0. `Sniper` : Awp 0,5, Aim, Reflexes, Positioning et GameSense à 0,125. Les autres rôles reprennent le vecteur de `Rifler` avec leur attribut clé.
- Couche IGL : Leadership 0,5, GameSense 0,25, Communication 0,25 ; part 0,25.
- Familiarité : 15, 3, 15, 8, 1. Profil : 6, 1, 2. Provenance `TestWorld.TestProvenance()`.
- Les valeurs de test (niveaux 1, 5, 7,5, 10, 15, 20, graine 12345, 1 000 tirages) sont des constantes de la fixture.

Nouveau fichier `Assets/_Project/Tests/EditMode/Simulation/RatingModelTests.cs` :

1. `The_test_model_is_valid` : `Validate()` vide.
2. `An_invalid_model_is_refused` (`TestCaseSource`, mutation → message attendu) :
   - vecteur déséquilibré ;
   - attribut manquant ;
   - attribut en double ;
   - rôle en double ;
   - rôle manquant ;
   - `InGameLeader` dans `roles` ;
   - leadership > 0 dans un rôle ;
   - part IGL 0, puis 1 ;
   - leadership nul dans la couche ;
   - attribut clé sans poids ;
   - `defaultPosition` `InGameLeader` ;
   - `maxSpread` 0 ;
   - défaut de familiarité 0 ;
   - provenance absente.
   
   Assertion : `errors.Any(e => e == attendu)`, avec message joint.
3. `A_calculator_refuses_an_invalid_model` : `Assert.Throws<ArgumentException>`.
4. `A_flat_profile_has_its_value_as_level_in_every_role` : v ∈ {1 ; 7,5 ; 20} × 6 positions × IGL oui/non, `Within(1e-12)`.
5. `Raising_an_attribute_by_one_raises_the_level_by_its_weight` : pour chaque clé et chaque attribut, l'écart égale le poids résolu (`Within(1e-12)`).
6. `The_awp_counts_for_a_sniper_and_not_for_a_rifler`.
7. `Attributes_outside_the_level_do_not_change_it` : adaptabilité, endurance, longévité, potentiel, personnalité et tempérament modifiés, niveau identique au bit près.
8. `The_igl_layer_mixes_position_and_calling` : `Level(x,(Support,true)) == 0,75·Level(x,(Support,false)) + 0,25·Σ w_igl x`.
9. `The_role_key_follows_the_profile` :
   - IGL principal et support secondaire → (Support, vrai) ;
   - IGL seul → (Rifler, vrai) ;
   - sniper principal et IGL secondaire → (Sniper, vrai) ;
   - profil null → (Rifler, faux) ;
   - deux secondaires : le premier non IGL de la liste.
10. `Explain_contributions_sum_to_the_level_and_are_logged` : somme `Within(1e-12)` ; contributions dans l'ordre de l'énumération ; une entrée `Category == "Niveau"`.
11. `The_familiarity_penalty_is_linear_and_capped` : f = 15 → 0 ; f = 20 → 0 ; f = 1 → 3 ; f = 8 → 1,5.
12. `Familiarity_defaults_follow_the_profile` : rôle tenu 15, rôle voisin 8, sniper non tenu 1 ; une valeur écrite dans `roleFamiliarity` l'emporte ; un IGL pondère les deux pénalités.
13. `Overall_reads_the_snapshot_in_force` : null sans instantané ; sinon niveau de l'instantané à la date, sous la clé du profil.
14. `The_level_never_depends_on_nationality_or_birth_year` : deux joueurs fictifs identiques sauf la nationalité et l'année de naissance, même `Overall`.

Nouveau fichier `Assets/_Project/Tests/EditMode/Simulation/AttributeBudgetTests.cs` :

15. `Fit_reaches_the_target_within_bounds` : 1 000 profils tirés par `DeterministicRng` (graine de la fixture, valeurs dans [1, 20]) × cibles {1, 5, 10, 15, 20} × 12 clés. Niveau `Within(1e-9)` de la cible ; chaque attribut dans [1, 20] et dans les bornes de `D`.
16. `Fit_is_deterministic_and_idempotent` : deux appels, égalité exacte case par case ; `Fit(Fit(x))` égal à `Fit(x)` à 1e-12 près ; un profil plat à R ciblé à R reste inchangé.
17. `Fit_never_shifts_a_zero_weight_attribute` : il n'est que borné.
18. `Fit_refuses_a_target_outside_the_scale` : 0,5 et 20,5 → `ArgumentOutOfRangeException`.
19. `The_typical_profile_has_the_target_level_and_the_role_shape` : AWP du sniper > R, AWP du fusilier < R, leadership d'un IGL > leadership d'un non-IGL. Passe `CheckProfile` (liste vide) pour chaque clé et R ∈ {1, 5, 10, 15, 20}.
20. `CheckProfile_flags_each_impossible_profile` : un cas par règle (au-dessus de R + D, attribut pondéré sous R − D, attribut clé trop bas). Il accepte un profil plat et une AWP basse chez un fusilier.
21. `CheckProfile_messages_carry_no_value` : aucun chiffre dans les messages (`msg.Any(char.IsDigit)` faux), car un complément ne doit révéler aucune valeur privée.

Tests de données (fichiers existants) :

22. `DataFilesTests` : `The_base_game_has_one_rating_model_for_counter_strike` : `RatingModels` contient exactement un modèle `cs` ; `RatingModelAt("cs", new DateTime(2026, 1, 5))` n'est pas null ; `new RatingCalculator(model)` ne lève pas d'exception.
23. `DataFilesTests` : `Every_resolved_weight_vector_of_the_base_game_sums_to_one` : 12 clés, somme `Within(1e-9)`, aucun poids négatif.
24. `DataValidationTests` :
    - ajouter `new object[] { "world/rating-models", "modèle de niveau", null }` à `Folders` (provenance absente, statut absent, fichier valide : couverts automatiquement) ;
    - ajouter `"RatingModel"` à `DataTypes` (fixture `TestRatings.Model()`).
25. `DataValidationTests` : `A_rating_model_without_valid_from_is_refused` : clé `validFrom` retirée → `InvalidDataException` (`[MustBeWritten]`).
26. `DataValidatorTests` : `Two_rating_models_of_a_game_in_force_at_the_same_date_are_an_error` : copie de `cs-moderne.json` sous un autre identifiant (même `validFrom`), message attendu dans `Errors`.
27. `WriterAndMigrationTests` : cas « modèle de niveau » dans la liste d'aller-retour (écrit, relu, identique et valide).

Vérifications avant commit :
- `dotnet test Tools/SimHarness/EM.Sim.Tests` vert ;
- `dotnet run --project Tools/validators` → 0 (le commit touche `Data/`, et le hook l'exige) ;
- tests EditMode dans l'éditeur, console propre ;
- `.meta` des nouveaux fichiers commités.

#### `Docs/DATA_SCHEMA.md`

- « Champs écrits obligatoirement » : ajouter `validFrom` d'un modèle de niveau (null = depuis toujours).
- « Origine des entités » : `RatingModel` parmi les règles et paramètres sans origine.
- « Dossiers et types » : ligne `world/rating-models/` | | `RatingModel` | modèle de niveau global (ADR-042).
- Nouvelle section `### RatingModel (EM.Sim.Core.Ratings)` :
  - champs `id`, `gameModuleId`, `validFrom` ;
  - `roles` : `role`, `keyAttribute`, `weights` (`attribute` : `Aim`, `Reflexes`, `RecoilControl`, `Positioning`, `Utility`, `GameSense`, `Communication`, `Awp`, `Leadership` ; `weight`) ;
  - `igl` : `share`, `defaultPosition`, `keyAttribute`, `weights` ;
  - `familiarity` : `fullFamiliarity`, `maxPenalty`, `heldRoleDefault`, `relatedRoleDefault`, `otherRoleDefault`, `relatedRoles` ;
  - `profile` : `maxSpread`, `keyAttributeMaxBelow`, `typicalTilt` ;
  - règles de `Validate()` (neuf attributs par vecteur, somme 1, leadership seulement dans la couche, six rôles de position, part dans ]0, 1[) ;
  - attributs exclus du niveau et pourquoi ; le moteur ne lit pas le niveau.
- « Validateurs » : un seul modèle par jeu et par `validFrom` (`Errors`).
- Hors `DATA_SCHEMA` (session principale) : ADR-042 dans `DECISIONS.md` ; `BACKLOG` (P0 n°2 : préalable « modèle » fait, méthode écrite et estimateur avec l'import ; P1 n°18) ; `STATUS`, `JOURNAL`, `CHANGELOG`. Note à l'ADR-037 : ses types de règles auront chacun leur dossier.

### 2c. Reporté, explicitement

- **Estimateur des réels**, avec l'import (P0 n°2) :
  - `RealPlayerRatingEstimator`, un `IResultContext` implémenté dans `EM.Data`, le bloc `estimation` du modèle (fenêtre, poids de statut et de couverture, paliers retenus, écart de placement, a priori, σ, z, bandes de potentiel), ses tests ;
  - il attend des tournois et des appartenances sourcés, la table des niveaux de Liquipedia vers les circuits, la correspondance des rôles de Liquipedia vers `PlayerRole` (essai de trois pages) et la date d'état (P0 n°9).
- **`Estimate<T>`** (P1 n°11) : avec l'estimateur, son premier consommateur.
- **`WorldParams` des années documentées** (P1 n°9), ancre du niveau des paliers : rendre nullables `medianMonthlySalary`, `annualPrizeMoney` et `sponsorMarket`, sur place, tant qu'aucun fichier n'existe.
- **Phase 5** :
  - générateur (bruit seedé, puis `Fit`, plafond `SkillFrontier.ceiling`, bornes du mode A) ;
  - écart de fiction entre coéquipiers réels ;
  - `TeamLevel` ;
  - progression sous le budget ;
  - forme, moral et fatigue (niveau du jour) ;
  - recalibrage des poids contre le moteur de round ;
  - critères C22 et C23 au GDD ;
  - `CheckProfile` branché au chargement des fiches fictives et des compléments ;
  - valeur par défaut d'un réel sans résultat.
- **Phase 7** : affichage (arrondi et intervalle pour un réel, étoiles relatives), rangement des profils tirés dans la sauvegarde.

### 2d. Questions ouvertes (chacune avec sa recommandation)

1. **Ancre du niveau des paliers** : `WorldParams.tiers[].averageLevel` (montants rendus nullables) ou une table dans le modèle ? Recommandation : `WorldParams`, une seule source, commune au générateur ; changement sur place avant le premier fichier. Choisis.
2. **Écart de fiction entre coéquipiers réels** : sans lui, cinq titulaires d'une même équipe ont le même niveau, au rôle près. Recommandation : oui en phase 5, à somme nulle dans l'équipe, borné par l'écart individuel, marqué « profil de cette partie » (prolongement de l'ADR-037), décidé par un ADR à ce moment-là. Choisis.
3. **Potentiel d'un réel** : tiré par partie dans une bande d'âge (fiction) ou formule fixe ? Recommandation : tiré, car il est inconnaissable et une formule fixe l'affirmerait. Choisis.
4. **Dossiers de l'ADR-037** (`ChemistryRules`, `PersonalityGenerationRules`, prévus dans `world/rules/`) : recommandation, un dossier par type (`world/chemistry-rules/`, `world/personality-rules/`) plutôt qu'un chargeur qui aiguille par une clé `type`. Choisis.
5. **`CheckProfile` au chargement** (fiches fictives de `Data/`, compléments) : recommandation, avec le générateur (phase 5), en `Warnings` ou `PackIssues` sans valeur, la fiche étant gardée ; rien cette session. Choisis.
6. **Valeurs de départ** : `maxSpread` 6, attribut clé à 1 point sous le niveau, part IGL 0,35, pénalité maximale 3 : à garder telles quelles jusqu'à la calibration. Recommandation : oui, aucun chiffre ne se justifie mieux avant le moteur. Choisis.
7. **Distinctions individuelles sourcées** (MVP d'un événement) comme seule preuve individuelle : recommandation, vérifier à l'essai de trois pages si l'infobox les porte, puis un ADR à part ; effet borné par l'écart individuel. Choisis.
8. **Identifiant du fichier** : `cs-moderne` (jeu et période) ou `rating-model-cs` ? Recommandation : `cs-moderne`, dans la ligne de `moderne-2025-vrs` et `mode-a-standard`. Choisis.

## Vérification de départ

`dotnet test Tools/SimHarness/EM.Sim.Tests` relancé par le juge le 2026-12-13 : 502 réussis, 0 échec (code 0). Base verte avant l'implémentation.
