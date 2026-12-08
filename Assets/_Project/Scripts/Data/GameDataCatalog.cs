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
using EM.Sim.Core.World;
using EM.Sim.Games.CounterStrike.Economy;
using EM.Sim.Games.CounterStrike.Meta;
using EM.Sim.Games.CounterStrike.Rules;
using Newtonsoft.Json.Linq;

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
    public sealed class GameDataCatalog
    {
        private const string BaseSource = "jeu de base";

        /// <summary>Sous-dossiers d'un pack ; un autre dossier est signalé et ignoré.</summary>
        private static readonly string[] PackFolders = { "names", "teams", "players", "staff", "tournaments" };

        /// <summary>Dossiers de Data/ où un .json est lu (premier niveau seulement) ; un .json ailleurs est une erreur de base.</summary>
        private static readonly string[] BaseFolders =
        {
            "eras/rulesets", "world/ecosystems", "world/careers", "eras/buy-policies", "world/params", "eras/tech",
            "teams", "players", "staff", "tournaments",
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
        /// Problèmes des packs (fiche ou pack écartés, dates impossibles, chevauchements, doutes préfixés « doute : »,
        /// détail de la garde des noms réels) : non bloquants, montrés à l'utilisateur. Leur texte cite des identifiants et
        /// des noms réels : il ne se recopie jamais dans un fichier versionné (rapport de calibration, document).
        /// </summary>
        public List<string> PackIssues { get; } = new List<string>();

        /// <summary>Doutes du jeu de base (dates imprécises) qui n'empêchent pas de jouer ; jamais d'entité de pack.</summary>
        public List<string> Warnings { get; } = new List<string>();

        /// <summary>
        /// Constats de la garde des noms réels (ADR-038, complément du 2026-12-08) : un fichier de Data/ contient un nom
        /// d'un pack Real ou Names. Liste séparée de Errors, non bloquante pour jouer (une coïncidence, par exemple un
        /// pseudo égal à un mot d'un nom de club fictif, ne doit pas empêcher de charger une partie) ; bloquante dans
        /// Tools/validators (code 1) et dans le hook de commit. Le texte cite le fichier de Data/ et le pack, jamais le
        /// nom ni l'identifiant d'une entité (le détail est dans PackIssues).
        /// </summary>
        public List<string> LeakGuardIssues { get; } = new List<string>();

        /// <summary>
        /// Nombre de noms distincts que la garde surveille, par pack Real ou Names chargé (identifiant du pack, ordre
        /// ordinal) ; un pack à 0 ne protège rien. Rempli par la garde, qui ne tourne que pour un pack de ces natures.
        /// </summary>
        public SortedDictionary<string, int> GuardedNameCounts { get; } = new SortedDictionary<string, int>(StringComparer.Ordinal);

        /// <summary>Noms de chaque pack de noms chargé (dossier names/), avec son pack et sa nature : pour la garde des noms réels.</summary>
        internal List<NameSource> NameSources { get; } = new List<NameSource>();

        /// <summary>
        /// Fiches de packs écartées (dès la lecture : Validate en échec, id en double ; ou par les validateurs), gardées
        /// pour la garde des noms réels et pour traiter une référence vers elles comme une fiche écartée.
        /// </summary>
        internal List<DiscardedEntity> DiscardedPackEntities { get; } = new List<DiscardedEntity>();

        /// <summary>
        /// Fichiers d'un pack Real ou Names qui n'ont pas pu être lus, ou ont été écartés à la lecture (lecture stricte,
        /// Validate, identifiant en double), par pack (ordre ordinal). La garde les signale comme erreur : leurs noms ne
        /// sont gardés que si leur JSON se lit en souple (SoftPackFiles).
        /// </summary>
        internal SortedDictionary<string, int> UnreadPackFileCounts { get; } = new SortedDictionary<string, int>(StringComparer.Ordinal);

        /// <summary>JSON relus en souple d'un fichier de pack refusé par la lecture stricte : seuls leurs champs de nom servent la garde.</summary>
        internal List<SoftFile> SoftPackFiles { get; } = new List<SoftFile>();

        internal sealed class SoftFile
        {
            public SoftFile(string packId, JToken root)
            {
                PackId = packId;
                Root = root;
            }

            public string PackId { get; }
            public JToken Root { get; }
        }

        /// <summary>Un fichier d'un pack refusé à la lecture : compté pour la garde et, si soft, relu en souple pour garder ses noms.</summary>
        private void NoteUnreadPackFile(PackManifest manifest, string file, bool soft)
        {
            if (manifest.Kind != PackKind.Real && manifest.Kind != PackKind.Names) return;
            UnreadPackFileCounts.TryGetValue(manifest.Id, out int count);
            UnreadPackFileCounts[manifest.Id] = count + 1;
            if (!soft) return;
            try
            {
                SoftPackFiles.Add(new SoftFile(manifest.Id, JToken.Parse(File.ReadAllText(file))));
            }
            catch (Exception e) when (!(e is OutOfMemoryException))
            {
                // JSON illisible même en souple : compté, rien de plus à garder.
            }
        }

        internal sealed class NameSource
        {
            public NameSource(string packId, PackKind kind, NamePack pack)
            {
                PackId = packId;
                Kind = kind;
                Pack = pack;
            }

            public string PackId { get; }
            public PackKind Kind { get; }
            public NamePack Pack { get; }
        }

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
        /// identifiants. Elle reste dans DiscardedPackEntities pour la garde des noms réels.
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
            catalog.Technologies = catalog.LoadBase<TacticalTechnology>(data, "eras/tech", "technologie");
            catalog.Organizations.AddRange(catalog.LoadBase<Organization>(data, "teams", "organisation"));
            catalog.Players.AddRange(catalog.LoadBase<Player>(data, "players", "joueur"));
            catalog.Staff.AddRange(catalog.LoadBase<StaffMember>(data, "staff", "staff"));
            catalog.Tournaments.AddRange(catalog.LoadBase<Tournament>(data, "tournaments", "tournoi"));

            catalog.CheckStrayFiles(data);
            catalog.Names = new DisplayNames();
            if (packIds != null) catalog.LoadPacks(ProjectPaths.PacksDirectory(projectRoot), packIds);
            DataValidator.Validate(catalog, projectRoot);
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
                        NoteUnreadPackFile(manifest, file, true);
                        continue;
                    }

                    Names.AddPack(names);
                    NameSources.Add(new NameSource(manifest.Id, manifest.Kind, names));
                }
                catch (Exception e) when (!(e is OutOfMemoryException))
                {
                    PackIssues.Add("pack " + manifest.Id + " : " + Path.GetFileName(file) + " illisible (" + e.GetType().Name + ") : " + e.Message + " ; fichier écarté");
                    NoteUnreadPackFile(manifest, file, true);
                }
            }
        }

        private void LoadPackEntities<T>(string directory, string folder, string label, PackManifest manifest, List<T> target) where T : class, IDataEntity
        {
            var files = JsonDataLoader.JsonFiles(Path.Combine(directory, folder));
            if (files.Length > 0 && manifest.Kind == PackKind.Names)
            {
                PackIssues.Add("pack " + manifest.Id + " : un pack de noms ne contient que names/ ; dossier " + folder + " écarté");
                foreach (var ignored in files) NoteUnreadPackFile(manifest, ignored, true);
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
                        NoteUnreadPackFile(manifest, file, false);
                        continue;
                    }

                    string duplicate = Register(entity, manifest.Id);
                    if (duplicate != null)
                    {
                        PackIssues.Add(prefix + duplicate + " ; fiche écartée");
                        DiscardedPackEntities.Add(new DiscardedEntity(entity, manifest.Id));
                        NoteUnreadPackFile(manifest, file, false);
                    }
                    else target.Add(entity);
                }
                catch (Exception e) when (!(e is OutOfMemoryException))
                {
                    PackIssues.Add("pack " + manifest.Id + " : " + Path.GetFileName(file) + " illisible (" + e.GetType().Name + ") : " + e.Message + " ; fichier écarté");
                    NoteUnreadPackFile(manifest, file, true);
                }
            }
        }

        /// <summary>Identifiant au bon format et égal au nom du fichier, Validate(), origine admise à cet emplacement.</summary>
        private static List<string> CheckEntity(string path, IDataEntity entity, PackManifest pack)
        {
            var errors = new List<string>();
            if (!DataIds.IsValid(entity.Id)) errors.Add("identifiant invalide (kebab-case ASCII attendu)");
            string fileName = Path.GetFileNameWithoutExtension(path);
            if (fileName != entity.Id) errors.Add("le fichier s'appelle " + fileName + ".json au lieu de " + entity.Id + ".json");
            errors.AddRange(entity.Validate());

            if (entity is IOriginEntity withOrigin && withOrigin.Origin != EntityOrigin.Unknown)
            {
                if (pack == null && withOrigin.Origin != EntityOrigin.Fictional)
                {
                    errors.Add(withOrigin.Origin == EntityOrigin.Real
                        ? "une entité réelle n'a pas sa place dans Data/ (dépôt public) : elle va dans un pack de UserData/packs/ (ADR-033)"
                        : "une entité " + withOrigin.Origin + " n'a pas sa place dans Data/, qui n'admet que des entités Fictional");
                }
                else if (pack != null && withOrigin.Origin != pack.AllowedOrigin)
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
