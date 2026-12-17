using System;
using System.Collections.Generic;
using System.IO;
using EM.Data.Json;
using EM.Data.Validation;
using EM.Sim.Core.Careers;
using EM.Sim.Core.Common;
using EM.Sim.Core.Competition;
using EM.Sim.Core.Organizations;
using EM.Sim.Core.People;
using EM.Sim.Core.Ratings;
using EM.Sim.Core.World;
using EM.Sim.Games.CounterStrike.Economy;
using EM.Sim.Games.CounterStrike.Meta;
using EM.Sim.Games.CounterStrike.Rules;

namespace EM.Data
{
    /// <summary>
    /// Données chargées depuis Data/ (jeu de base, dépôt public), puis, seulement si on les demande, depuis des packs de
    /// UserData/packs/ (locaux) : la source du monde se choisit à la création de partie (ADR-034), et ni les tests ni le
    /// runner ne lisent de pack. Erreurs du jeu de base : bloquantes (Errors), un test vérifie qu'il n'y en a aucune et
    /// l'amorce refusera un catalogue qui en contient ; un fichier illisible du jeu de base lève une exception. Problèmes
    /// d'un pack : non bloquants (PackIssues) ; un manifeste invalide écarte le pack, une fiche invalide ou dont une
    /// référence (structure, joueur) est introuvable ou hors de portée est écartée (retirée des listes, ADR-038) ; une
    /// date impossible, un chevauchement ou un doute sont signalés sans écarter la fiche. Errors et Warnings ne citent pas
    /// l'identifiant ni le nom d'une structure de pack, même écartée (visé par des tests, pas exhaustif ; ADR-038).
    /// </summary>
    public sealed partial class GameDataCatalog
    {
        private const string BaseSource = "jeu de base";

        /// <summary>Sous-dossiers d'un pack ; un autre dossier est signalé et ignoré.</summary>
        private static readonly string[] PackFolders = { "names", "teams", "players", "staff", "tournaments", ComplementsFolder };

        /// <summary>Dossiers de Data/ où un .json est lu (premier niveau seulement) ; un .json ailleurs est une erreur de base.</summary>
        private static readonly string[] BaseFolders =
        {
            "eras/rulesets", "world/ecosystems", "world/careers", "eras/buy-policies", "world/params", "world/rating-models", "world/data-state", "world/import-maps",
            "eras/tech", "teams", "players", "staff", "tournaments",
        };

        /// <summary>Identifiants déjà pris, par type d'entité : identifiant → source (jeu de base ou identifiant du pack).</summary>
        private readonly Dictionary<Type, Dictionary<string, string>> _ids = new Dictionary<Type, Dictionary<string, string>>();

        private GameDataCatalog()
        {
        }

        public RulesetTimeline Rulesets { get; private set; }
        public List<EcosystemDefinition> Ecosystems { get; private set; }
        public List<ModeAProfile> ModeAProfiles { get; private set; }
        public List<BuyPolicy> BuyPolicies { get; private set; }
        public List<WorldParams> WorldParams { get; private set; }

        /// <summary>Modèles du niveau global (ADR-042), un par jeu et par date de début.</summary>
        public List<RatingModel> RatingModels { get; private set; }

        /// <summary>Dates d'état de Data/ (ADR-043), un fichier par jeu.</summary>
        public List<DataState> DataStates { get; private set; }

        /// <summary>Tables de rangement de l'import (ADR-046), une par jeu et par source.</summary>
        public List<ImportMap> ImportMaps { get; private set; }
        public List<TacticalTechnology> Technologies { get; private set; }

        /// <summary>Structures du jeu de base, puis des packs chargés.</summary>
        public List<Organization> Organizations { get; } = new List<Organization>();

        public List<Player> Players { get; } = new List<Player>();
        public List<StaffMember> Staff { get; } = new List<StaffMember>();
        public List<Tournament> Tournaments { get; } = new List<Tournament>();

        /// <summary>Packs chargés, dans l'ordre demandé.</summary>
        public List<PackManifest> Packs { get; } = new List<PackManifest>();

        public DisplayNames Names { get; private set; }

        /// <summary>Erreurs du jeu de base (Data/) : bloquantes.</summary>
        public List<string> Errors { get; } = new List<string>();

        /// <summary>
        /// Problèmes des packs (fiche ou pack écartés, dates impossibles, chevauchements, doutes préfixés « doute : ») :
        /// non bloquants, montrés à l'utilisateur. Leur texte cite des identifiants et peut citer des données privées d'un
        /// pack : il ne se recopie jamais dans un fichier versionné (rapport de calibration, document).
        /// </summary>
        public List<string> PackIssues { get; } = new List<string>();

        /// <summary>Doutes du jeu de base (dates imprécises) qui n'empêchent pas de jouer ; jamais d'entité de pack.</summary>
        public List<string> Warnings { get; } = new List<string>();

        /// <summary>
        /// Fiches de packs écartées (dès la lecture : Validate en échec, id en double ; ou par les validateurs), gardées
        /// pour traiter une référence vers elles comme une fiche écartée.
        /// </summary>
        internal List<DiscardedEntity> DiscardedPackEntities { get; } = new List<DiscardedEntity>();

        internal sealed class DiscardedEntity
        {
            public DiscardedEntity(IDataEntity entity, string packId)
            {
                Entity = entity;
                PackId = packId;
            }

            public IDataEntity Entity { get; }
            public string PackId { get; }
        }

        /// <summary>
        /// Écarte une fiche de pack (structure, joueur, staff ou tournoi) : retirée de sa liste et de l'index des
        /// identifiants. Elle reste dans DiscardedPackEntities pour les références qui la visent.
        /// </summary>
        internal void DiscardPackEntity(IDataEntity entity, string packId)
        {
            bool removed = false;
            if (entity is Organization organization) removed = Organizations.Remove(organization);
            else if (entity is Player player) removed = Players.Remove(player);
            else if (entity is StaffMember staff) removed = Staff.Remove(staff);
            else if (entity is Tournament tournament) removed = Tournaments.Remove(tournament);
            if (!removed) return;
            if (_ids.TryGetValue(entity.GetType(), out var sources)) sources.Remove(entity.Id);
            DiscardedPackEntities.Add(new DiscardedEntity(entity, packId));
        }

        /// <summary>Jeu de base seul : ce que chargent les tests et le runner.</summary>
        public static GameDataCatalog Load(string projectRoot) => Load(projectRoot, null);

        /// <summary>
        /// Jeu de base, puis les packs demandés, dans cet ordre (le dernier l'emporte pour les noms affichés). Un pack
        /// absent ou invalide est signalé dans PackIssues ; au plus un pack réel est chargé.
        /// </summary>
        public static GameDataCatalog Load(string projectRoot, IEnumerable<string> packIds)
        {
            if (projectRoot == null) throw new ArgumentNullException(nameof(projectRoot));
            string data = ProjectPaths.DataDirectory(projectRoot);
            var catalog = new GameDataCatalog();

            catalog.Rulesets = new RulesetTimeline(catalog.LoadBase<CsRuleset>(data, "eras/rulesets", "règles"));
            catalog.Ecosystems = catalog.LoadBase<EcosystemDefinition>(data, "world/ecosystems", "écosystème");
            catalog.ModeAProfiles = catalog.LoadBase<ModeAProfile>(data, "world/careers", "profil");
            catalog.BuyPolicies = catalog.LoadBase<BuyPolicy>(data, "eras/buy-policies", "profil d'achat");
            if (catalog.BuyPolicies.Count == 0) catalog.Errors.Add("aucun profil d'achat d'IGL");
            catalog.WorldParams = catalog.LoadBase<WorldParams>(data, "world/params", "paramètres du monde");
            catalog.RatingModels = catalog.LoadBase<RatingModel>(data, "world/rating-models", "modèle de niveau");
            catalog.DataStates = catalog.LoadBase<DataState>(data, "world/data-state", "date d'état");
            catalog.ImportMaps = catalog.LoadBase<ImportMap>(data, "world/import-maps", "table d'import");
            catalog.Technologies = catalog.LoadBase<TacticalTechnology>(data, "eras/tech", "technologie");
            catalog.Organizations.AddRange(catalog.LoadBase<Organization>(data, "teams", "organisation"));
            catalog.Players.AddRange(catalog.LoadBase<Player>(data, "players", "joueur"));
            catalog.Staff.AddRange(catalog.LoadBase<StaffMember>(data, "staff", "staff"));
            catalog.Tournaments.AddRange(catalog.LoadBase<Tournament>(data, "tournaments", "tournoi"));

            catalog.CheckStrayFiles(data);
            // Un import interrompu laisse Data/ à moitié promu : le jeu ne le charge pas dans cet état (ADR-046, QA 20 m-f).
            if (ValidatorReport.ImportIsPending(projectRoot)) catalog.Errors.Add(ValidatorReport.PendingImportMessage);
            catalog.Names = new DisplayNames();
            if (packIds != null) catalog.LoadPacks(ProjectPaths.PacksDirectory(projectRoot), packIds);

            // Compléments de pack (ADR-040) : après les packs, avant les validateurs, une seule fois par chargement.
            catalog.ApplyComplements();
            catalog.CheckPackReferenceDates();
            DataValidator.Validate(catalog);
            return catalog;
        }

        /// <summary>
        /// Packs présents dans UserData/packs/, pour le choix de la source du monde : manifestes valides, et problèmes
        /// (dossier sans manifeste, manifeste invalide, fichier isolé d'avant la version 1).
        /// </summary>
        public static List<PackManifest> ListPacks(string projectRoot, List<string> issues)
        {
            var result = new List<PackManifest>();
            string packs = ProjectPaths.PacksDirectory(projectRoot);
            if (!Directory.Exists(packs)) return result;
            foreach (var file in JsonDataLoader.JsonFiles(packs))
            {
                issues?.Add(Path.GetFileName(file) + " : un pack est un dossier (pack.json et ses sous-dossiers) ; mettre les données à jour avec « dotnet run --project Tools/migrations »");
            }

            var directories = Directory.GetDirectories(packs);
            Array.Sort(directories, StringComparer.Ordinal);
            foreach (var directory in directories)
            {
                string name = Path.GetFileName(directory);
                if (name.StartsWith(".", StringComparison.Ordinal)) continue;
                var manifest = ReadManifest(directory, name, issues);
                if (manifest != null) result.Add(manifest);
            }

            return result;
        }

        /// <summary>Écosystème en vigueur à une date pour une région ; null s'il n'y en a pas.</summary>
        public EcosystemDefinition EcosystemAt(DateTime date, string regionId)
        {
            foreach (var ecosystem in Ecosystems)
            {
                if (ecosystem.IsValidAt(date) && ecosystem.RegionIds.Contains(regionId)) return ecosystem;
            }

            return null;
        }

        /// <summary>
        /// Modèle de niveau en vigueur à une date pour un jeu : parmi ceux du jeu dont le début est absent (depuis toujours)
        /// ou antérieur ou égal à la date, celui qui commence le plus tard ; null s'il n'y en a pas. Parcours dans l'ordre
        /// de chargement et comparaisons strictes : à égalité (refusée par les validateurs), le premier chargé.
        /// </summary>
        public RatingModel RatingModelAt(string gameModuleId, DateTime date)
        {
            RatingModel best = null;
            foreach (var model in RatingModels)
            {
                if (model == null || !string.Equals(model.GameModuleId, gameModuleId, StringComparison.Ordinal)) continue;
                if (model.ValidFrom != null && model.ValidFrom.Value > date) continue;
                if (best == null || StartsLater(model.ValidFrom, best.ValidFrom)) best = model;
            }

            return best;
        }

        /// <summary>
        /// Date d'état de Data/ pour un jeu (ADR-043) : celle du premier fichier du jeu qui en écrit une ; null si aucun
        /// état réel n'a été importé pour ce jeu. Plus d'un fichier par jeu est une erreur des validateurs.
        /// </summary>
        public DateTime? StateDateOf(string gameModuleId)
        {
            foreach (var state in DataStates)
            {
                if (state == null || state.StateDate == null) continue;
                if (string.Equals(state.GameModuleId, gameModuleId, StringComparison.Ordinal)) return state.StateDate;
            }

            return null;
        }

        /// <summary>
        /// Raison du refus d'un départ de carrière à une date, ou null s'il est admis (ADR-043, qui amende l'ADR-036). Avec
        /// une date d'état de Data/ pour ce jeu, le départ est exactement cette date ; sinon, avec un pack réel chargé pour
        /// ce jeu, exactement sa date de référence ; sinon toute date (les contrôles de couverture de la création de
        /// partie s'appliquent à part). Un départ avec une heure est refusé ; les jours se comparent à égalité.
        /// </summary>
        public string CareerStartIssue(string gameModuleId, DateTime start)
        {
            if (start.TimeOfDay != TimeSpan.Zero) return "départ avec une heure : une date seule est attendue";
            var state = StateDateOf(gameModuleId);
            if (state != null)
            {
                return start == state.Value
                    ? null
                    : "départ le " + DatedPeriods.Day(start) + " refusé : la carrière part de la date d'état de Data/, le " + DatedPeriods.Day(state.Value);
            }

            foreach (var pack in Packs)
            {
                if (pack.Kind != PackKind.Real || pack.ReferenceDate == null) continue;
                if (!string.Equals(pack.GameModuleId, gameModuleId, StringComparison.Ordinal)) continue;
                return start == pack.ReferenceDate.Value
                    ? null
                    : "départ le " + DatedPeriods.Day(start) + " refusé : la carrière part de la date de référence du pack réel " + pack.Id + ", le " + DatedPeriods.Day(pack.ReferenceDate.Value);
            }

            return null;
        }

        /// <summary>
        /// Un pack réel dont la date de référence diffère de la date d'état de Data/ pour son jeu : constat, pack gardé
        /// (ADR-043).
        /// </summary>
        private void CheckPackReferenceDates()
        {
            foreach (var pack in Packs)
            {
                if (pack.Kind != PackKind.Real || pack.ReferenceDate == null) continue;
                var state = StateDateOf(pack.GameModuleId);
                if (state == null || state.Value == pack.ReferenceDate.Value) continue;
                PackIssues.Add("pack " + pack.Id + " : date de référence " + DatedPeriods.Day(pack.ReferenceDate.Value) + " différente de la date d'état de Data/ (" + DatedPeriods.Day(state.Value) + ") : ses blocs décrivent un autre moment");
            }
        }

        /// <summary>Début strictement plus tardif ; null (depuis toujours) est le plus tôt.</summary>
        private static bool StartsLater(DateTime? candidate, DateTime? current) =>
            candidate != null && (current == null || candidate.Value > current.Value);

        /// <summary>Pack d'où vient une entité d'un type donné ; null pour le jeu de base ou un identifiant inconnu.</summary>
        public string PackOf<T>(string id)
        {
            if (id == null || !_ids.TryGetValue(typeof(T), out var sources) || !sources.TryGetValue(id, out var source)) return null;
            return source == BaseSource ? null : source;
        }

        /// <summary>
        /// Parcourt Data/ (hors _cache/) : un .json qui n'est pas au premier niveau d'un dossier connu ne serait jamais lu,
        /// ou y dormirait sans contrôle ; c'est une erreur de base. Garde du dépôt public : aucune donnée n'y échappe.
        /// </summary>
        private void CheckStrayFiles(string dataDirectory)
        {
            if (!Directory.Exists(dataDirectory)) return;
            string root = Path.GetFullPath(dataDirectory).TrimEnd(Path.DirectorySeparatorChar);
            var known = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var folder in BaseFolders) known.Add(Path.GetFullPath(Path.Combine(root, folder)).TrimEnd(Path.DirectorySeparatorChar));
            string cache = Path.GetFullPath(Path.Combine(root, "_cache")).TrimEnd(Path.DirectorySeparatorChar);
            var found = new List<string>();
            CollectJson(root, cache, found);
            found.Sort(StringComparer.Ordinal);
            foreach (var file in found)
            {
                string directory = Path.GetDirectoryName(file).TrimEnd(Path.DirectorySeparatorChar);
                if (known.Contains(directory)) continue;
                string relative = file.Substring(root.Length + 1).Replace(Path.DirectorySeparatorChar, '/');
                Errors.Add("fichier " + relative + " : hors d'un dossier connu de Data/ (" + string.Join(", ", BaseFolders) + "), il ne serait jamais lu");
            }
        }

        private static void CollectJson(string directory, string skip, List<string> found)
        {
            foreach (var file in Directory.GetFiles(directory, "*.json", SearchOption.TopDirectoryOnly)) found.Add(file);
            foreach (var sub in Directory.GetDirectories(directory))
            {
                if (string.Equals(sub.TrimEnd(Path.DirectorySeparatorChar), skip, StringComparison.OrdinalIgnoreCase)) continue;
                CollectJson(sub, skip, found);
            }
        }

        private List<T> LoadBase<T>(string dataDirectory, string folder, string label) where T : class, IDataEntity
        {
            var result = new List<T>();
            foreach (var file in JsonDataLoader.LoadDirectoryWithPaths<T>(Path.Combine(dataDirectory, folder)))
            {
                var errors = CheckEntity(file.Path, file.Value, null);
                foreach (var error in errors) Errors.Add(label + " " + file.Value.Id + " : " + error);
                if (errors.Count > 0) _baseErrorIds.Add(typeof(T).Name + "|" + file.Value.Id);
                string duplicate = Register(file.Value, BaseSource);
                if (duplicate == null) result.Add(file.Value);
                else Errors.Add(label + " " + file.Value.Id + " : " + duplicate);
            }

            return result;
        }

        private void LoadPacks(string packsDirectory, IEnumerable<string> packIds)
        {
            bool realLoaded = false;
            var requested = new HashSet<string>();
            foreach (var id in packIds)
            {
                if (id == null || !requested.Add(id)) continue;
                string directory = Path.Combine(packsDirectory, id);
                if (!DataIds.IsValid(id) || !Directory.Exists(directory))
                {
                    PackIssues.Add("pack " + id + " : introuvable dans UserData/packs/");
                    continue;
                }

                var manifest = ReadManifest(directory, id, PackIssues);
                if (manifest == null) continue;
                if (manifest.Kind == PackKind.Real)
                {
                    if (realLoaded)
                    {
                        PackIssues.Add("pack " + id + " : un seul pack réel par partie ; pack écarté");
                        continue;
                    }

                    realLoaded = true;
                }

                Packs.Add(manifest);
                LoadNames(directory, manifest);
                LoadPackEntities(directory, "teams", "organisation", manifest, Organizations);
                LoadPackEntities(directory, "players", "joueur", manifest, Players);
                LoadPackEntities(directory, "staff", "staff", manifest, Staff);
                LoadPackEntities(directory, "tournaments", "tournoi", manifest, Tournaments);
                LoadComplements(directory, manifest);
                foreach (var file in JsonDataLoader.JsonFiles(directory))
                {
                    if (!string.Equals(Path.GetFileName(file), "pack.json", StringComparison.OrdinalIgnoreCase))
                    {
                        PackIssues.Add("pack " + manifest.Id + " : fichier hors d'un dossier lu, ignoré : " + Path.GetFileName(file));
                    }
                }

                foreach (var sub in Directory.GetDirectories(directory))
                {
                    string name = Path.GetFileName(sub);
                    if (Array.IndexOf(PackFolders, name) < 0) PackIssues.Add("pack " + manifest.Id + " : dossier inconnu ignoré : " + name);
                }
            }

            foreach (var manifest in Packs)
            {
                foreach (var dependency in manifest.DependsOn)
                {
                    if (!Packs.Exists(p => p.Id == dependency)) PackIssues.Add("pack " + manifest.Id + " : dépend du pack " + dependency + ", qui n'est pas chargé");
                }
            }
        }

        /// <summary>Manifeste lu et valide, ou null avec la raison dans issues.</summary>
        private static PackManifest ReadManifest(string directory, string folderName, List<string> issues)
        {
            string path = Path.Combine(directory, "pack.json");
            if (!File.Exists(path))
            {
                issues?.Add("pack " + folderName + " : manifeste pack.json manquant ; pack écarté");
                return null;
            }

            try
            {
                var manifest = JsonDataLoader.LoadFile<PackManifest>(path);
                var errors = manifest.Validate();
                if (manifest.Id != folderName) errors.Add("l'identifiant du manifeste (" + manifest.Id + ") n'est pas le nom du dossier");
                if (errors.Count == 0) return manifest;
                foreach (var error in errors) issues?.Add("pack " + folderName + " : " + error);
                issues?.Add("pack " + folderName + " : manifeste invalide ; pack écarté");
                return null;
            }
            catch (Exception e) when (!(e is OutOfMemoryException))
            {
                issues?.Add("pack " + folderName + " : pack.json illisible (" + e.GetType().Name + ") : " + e.Message + " ; pack écarté");
                return null;
            }
        }

        private void LoadNames(string directory, PackManifest manifest)
        {
            foreach (var file in JsonDataLoader.JsonFiles(Path.Combine(directory, "names")))
            {
                try
                {
                    var names = JsonDataLoader.LoadFile<NamePack>(file);
                    var errors = names.Validate();
                    if (names.Id != Path.GetFileNameWithoutExtension(file)) errors.Add("le fichier ne porte pas le nom de son identifiant");
                    if (errors.Count > 0)
                    {
                        foreach (var error in errors) PackIssues.Add("pack " + manifest.Id + " : noms " + names.Id + " : " + error);
                        PackIssues.Add("pack " + manifest.Id + " : noms " + names.Id + " écartés");
                        continue;
                    }

                    Names.AddPack(names);
                }
                catch (Exception e) when (!(e is OutOfMemoryException))
                {
                    PackIssues.Add("pack " + manifest.Id + " : " + Path.GetFileName(file) + " illisible (" + e.GetType().Name + ") : " + e.Message + " ; fichier écarté");
                }
            }
        }

        private void LoadPackEntities<T>(string directory, string folder, string label, PackManifest manifest, List<T> target) where T : class, IDataEntity
        {
            var files = JsonDataLoader.JsonFiles(Path.Combine(directory, folder));
            if (files.Length > 0 && manifest.Kind == PackKind.Names)
            {
                PackIssues.Add("pack " + manifest.Id + " : un pack de noms ne contient que names/ ; dossier " + folder + " écarté");
                return;
            }

            foreach (var file in files)
            {
                try
                {
                    var entity = JsonDataLoader.LoadFile<T>(file);
                    string prefix = "pack " + manifest.Id + " : " + label + " " + entity.Id + " : ";
                    var errors = CheckEntity(file, entity, manifest);
                    if (errors.Count > 0)
                    {
                        foreach (var error in errors) PackIssues.Add(prefix + error);
                        PackIssues.Add(prefix + "fiche écartée");
                        DiscardedPackEntities.Add(new DiscardedEntity(entity, manifest.Id));
                        continue;
                    }

                    string duplicate = Register(entity, manifest.Id);
                    if (duplicate != null)
                    {
                        // Une fiche réelle au même identifiant qu'une entité de Data/ reste un doublon (ADR-040) : ses blocs privés
                        // se rattachent par un complément.
                        string hint = duplicate.Contains(BaseSource) && manifest.Kind == PackKind.Real
                            ? " ; pour rattacher des blocs privés à une entité de Data/, utiliser un complément (dossier complements/)"
                            : string.Empty;
                        PackIssues.Add(prefix + duplicate + " ; fiche écartée" + hint);
                        DiscardedPackEntities.Add(new DiscardedEntity(entity, manifest.Id));
                    }
                    else target.Add(entity);
                }
                catch (Exception e) when (!(e is OutOfMemoryException))
                {
                    PackIssues.Add("pack " + manifest.Id + " : " + Path.GetFileName(file) + " illisible (" + e.GetType().Name + ") : " + e.Message + " ; fichier écarté");
                }
            }
        }

        /// <summary>Identifiant au bon format et égal au nom du fichier, Validate(), origine admise à cet emplacement, et, pour une entité réelle de Data/, le contrôle « rien de privé ».</summary>
        internal static List<string> CheckEntity(string path, IDataEntity entity, PackManifest pack)
        {
            var errors = new List<string>();
            if (!DataIds.IsValid(entity.Id)) errors.Add("identifiant invalide (kebab-case ASCII attendu)");
            string fileName = Path.GetFileNameWithoutExtension(path);
            if (fileName != entity.Id) errors.Add("le fichier s'appelle " + fileName + ".json au lieu de " + entity.Id + ".json");
            errors.AddRange(entity.Validate());

            if (entity is IOriginEntity withOrigin && withOrigin.Origin != EntityOrigin.Unknown)
            {
                if (pack == null)
                {
                    // Data/ (dépôt public) admet les entités Fictional et Real (ADR-039) ; une entité Real n'y porte rien de privé.
                    if (withOrigin.Origin == EntityOrigin.Real) errors.AddRange(PublicDataRules.Check(withOrigin));
                    else if (withOrigin.Origin == EntityOrigin.Fictional) errors.AddRange(PublicDataRules.CheckFictional(withOrigin));
                    else
                    {
                        errors.Add("une entité " + withOrigin.Origin + " n'a pas sa place dans Data/, qui n'admet que des entités Fictional et Real");
                    }
                }
                else if (withOrigin.Origin != pack.AllowedOrigin)
                {
                    errors.Add("origine " + withOrigin.Origin + " dans un pack " + pack.Kind + ", qui n'admet que " + pack.AllowedOrigin);
                }
            }

            return errors;
        }

        /// <summary>Enregistre l'identifiant ; renvoie la raison du refus s'il est déjà pris par une entité du même type.</summary>
        private string Register(IDataEntity entity, string source)
        {
            if (entity.Id == null) return null;
            if (!_ids.TryGetValue(entity.GetType(), out var sources))
            {
                sources = new Dictionary<string, string>();
                _ids[entity.GetType()] = sources;
            }

            if (sources.TryGetValue(entity.Id, out var existing))
            {
                return "identifiant déjà pris (" + (existing == BaseSource ? BaseSource : "pack " + existing) + ")";
            }

            sources[entity.Id] = source;
            return null;
        }
    }
}
