using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using EM.Data.Json;
using Newtonsoft.Json.Linq;

namespace EM.Data.Migrations
{
    /// <summary>Ce qu'une migration a fait (ou ferait, à blanc) et ce qu'elle n'a pas pu faire.</summary>
    public sealed class MigrationReport
    {
        public List<string> Changes { get; } = new List<string>();
        public List<string> Errors { get; } = new List<string>();
    }

    /// <summary>
    /// Met Data/ et UserData/packs/ à la version courante du schéma, version par version, en travaillant sur le JSON brut
    /// (les types C# ne connaissent que la version courante). Une seconde exécution ne change rien. Un fichier de
    /// UserData/ (local, non versionné) est copié en « .v0.bak » avant d'être transformé.
    /// Version 0 → 1 (ADR-034) : « schemaVersion » ajouté en tête de chaque fichier, sans autre changement de forme ;
    /// ClubProfile de Data/teams/archetypes/ → Organization de Data/teams/ ; pack de noms isolé
    /// (UserData/packs/&lt;id&gt;.json) → dossier de pack (pack.json de nature Names et names/&lt;id&gt;.json) ; fiche de
    /// joueur ou de staff : occupation et langues du profil passent dans le bloc « details » (ADR-040), avec la provenance du profil ;
    /// écosystème : chaque palier et circuit reçoit « nameProvenance » en Design (ADR-041).
    /// </summary>
    public static class DataMigrator
    {
        private const string ArchetypesFolder = "teams/archetypes";
        private const string EcosystemsFolder = "world/ecosystems";
        private const string BackupSuffix = ".v0.bak";
        private const string NeutralNameNotes = "libellé neutre d'avant l'ADR-041";

        /// <summary>Dossiers de Data/ que la migration connaît (DATA_SCHEMA) ; le reste, Data/_cache/ compris, n'est pas touché.</summary>
        private static readonly string[] DataFolders =
        {
            "eras/rulesets", "eras/buy-policies", "eras/tech", "world/ecosystems", "world/careers",
            "world/params", "world/rating-models", "world/data-state", "world/import-maps", ArchetypesFolder, "teams", "players", "staff", "tournaments",
        };

        /// <summary>Champs d'un ClubProfile de la version 0 : un champ inattendu arrête sa migration au lieu d'être perdu.</summary>
        private static readonly string[] ClubProfileFields =
        {
            "id", "defaultName", "regionId", "activeFromYear", "activeUntilYear", "startingCash", "monthlyUpkeep",
            "transferBudget", "sponsorIds", "hasGamingHouse", "reputation", "fanBase", "currentCircuitId", "dna",
            "expectations", "provenance",
        };

        public static MigrationReport Run(string root, bool dryRun)
        {
            if (root == null) throw new ArgumentNullException(nameof(root));
            var report = new MigrationReport();
            string data = ProjectPaths.DataDirectory(root);
            if (Directory.Exists(data)) MigrateData(data, dryRun, report);
            string packs = ProjectPaths.PacksDirectory(root);
            if (Directory.Exists(packs)) MigratePacks(packs, dryRun, report);
            return report;
        }

        /// <summary>Ajoute « schemaVersion » en première propriété de l'objet racine, sans toucher au reste du texte.</summary>
        public static string InsertSchemaVersion(string text)
        {
            int brace = text.IndexOf('{');
            if (brace < 0) throw new InvalidDataException("objet JSON attendu");
            string newline = "\n";
            string indent = "  ";
            int lineEnd = text.IndexOf('\n', brace);
            if (lineEnd >= 0)
            {
                if (lineEnd > 0 && text[lineEnd - 1] == '\r') newline = "\r\n";
                int start = lineEnd + 1;
                int end = start;
                while (end < text.Length && (text[end] == ' ' || text[end] == '\t')) end++;
                if (end > start) indent = text.Substring(start, end - start);
            }

            return text.Substring(0, brace + 1) + newline + indent + "\"schemaVersion\": " +
                DataSchema.CurrentVersion.ToString(CultureInfo.InvariantCulture) + "," + text.Substring(brace + 1);
        }

        /// <summary>
        /// ClubProfile (version 0) → Organization (version 1). Le club d'origine est fictif (les archétypes de la version 0 sont inventés ; Data/ admet aussi des entités réelles sourcées, ADR-039, mais la migration n'en produit pas) ;
        /// sa fondation garde la seule année connue, et son état devient un instantané daté du début du premier écosystème
        /// qui contient son circuit (snapshotDate), pour qu'il ne cite pas un circuit ou une carte d'une autre époque.
        /// </summary>
        public static JObject ClubProfileToOrganization(JObject club, DateTime snapshotDate)
        {
            var unexpected = new List<string>();
            foreach (var property in club.Properties())
            {
                if (Array.IndexOf(ClubProfileFields, property.Name) < 0) unexpected.Add(property.Name);
            }

            if (unexpected.Count > 0) throw new InvalidDataException("champs inattendus d'un ClubProfile : " + string.Join(", ", unexpected));
            int from = Required(club, "activeFromYear").Value<int>();
            var organization = new JObject
            {
                ["schemaVersion"] = DataSchema.CurrentVersion,
                ["id"] = Required(club, "id"),
                ["origin"] = "Fictional",
                ["gameModuleId"] = "cs",
                ["defaultName"] = Required(club, "defaultName"),
                ["regionId"] = Required(club, "regionId"),
                ["foundedOn"] = Year(from),
            };

            // activeUntilYear était inclus (dernière année active) ; dissolvedOn est exclu : l'année suivante.
            JToken until = club["activeUntilYear"];
            organization["dissolvedOn"] = until != null && until.Type != JTokenType.Null ? (JToken)Year(until.Value<int>() + 1) : JValue.CreateNull();
            if (snapshotDate.Year < from) throw new InvalidDataException("le circuit du club n'existe qu'avant sa fondation");
            var snapshot = new JObject
            {
                ["asOf"] = snapshotDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                ["circuitId"] = Required(club, "currentCircuitId"),
                ["cash"] = Required(club, "startingCash"),
                ["monthlyUpkeep"] = Required(club, "monthlyUpkeep"),
                ["transferBudget"] = Required(club, "transferBudget"),
                ["sponsorIds"] = club["sponsorIds"] ?? new JArray(),
                ["hasGamingHouse"] = Required(club, "hasGamingHouse"),
                ["reputation"] = Required(club, "reputation"),
                ["fanBase"] = Required(club, "fanBase"),
            };

            // L'ADN de la version 0 mêlait l'identité durable et le climat du vestiaire, séparés en version 1.
            var dna = (JObject)Required(club, "dna");
            snapshot["dna"] = new JObject
            {
                ["playstyle"] = Required(dna, "playstyle"),
                ["iglAuthority"] = Required(dna, "iglAuthority"),
                ["hierarchy"] = Required(dna, "hierarchy"),
                ["systemRigidity"] = Required(dna, "systemRigidity"),
            };
            snapshot["climate"] = new JObject
            {
                ["cohesion"] = Required(dna, "cohesion"),
                ["morale"] = Required(dna, "morale"),
                ["egoTension"] = Required(dna, "egoTension"),
                ["inCrisis"] = Required(dna, "inCrisis"),
                ["mapBooks"] = dna["mapBooks"] ?? new JArray(),
            };

            if (club["expectations"] != null && club["expectations"].Type != JTokenType.Null) snapshot["expectations"] = club["expectations"];
            organization["snapshots"] = new JArray(snapshot);
            organization["provenance"] = Required(club, "provenance");
            return organization;
        }

        /// <summary>Pack de noms isolé (version 0) → manifeste de nature Names et pack de noms (version 1).</summary>
        public static (JObject Manifest, JObject Names) NamePackToFolderPack(JObject namePack)
        {
            string id = Required(namePack, "id").Value<string>();
            var manifest = new JObject
            {
                ["schemaVersion"] = DataSchema.CurrentVersion,
                ["id"] = id,
                ["kind"] = "Names",
                ["label"] = "Noms affichés (" + id + ")",
                ["gameModuleId"] = "cs",
                ["referenceDate"] = JValue.CreateNull(),
                ["provenance"] = new JObject
                {
                    ["status"] = "Unverified",
                    ["sources"] = new JArray(),
                    ["notes"] = "Pack de noms de la version 0 du schéma, migré par Tools/migrations ; sa provenance n'était pas renseignée.",
                },
            };

            var names = new JObject { ["schemaVersion"] = DataSchema.CurrentVersion };
            foreach (var property in namePack.Properties()) names[property.Name] = property.Value;
            return (manifest, names);
        }

        private static void MigrateData(string data, bool dryRun, MigrationReport report)
        {
            var paths = new List<string>();
            foreach (var folder in DataFolders) paths.AddRange(JsonDataLoader.JsonFiles(Path.Combine(data, folder.Replace('/', Path.DirectorySeparatorChar))));
            paths.Sort(StringComparer.Ordinal);
            foreach (var path in paths)
            {
                string relative = Relative(data, path);
                if (!TryReadVersion(path, relative, report, out string text, out JObject json, out int version)) continue;
                if (version == DataSchema.CurrentVersion) continue;
                if (version > DataSchema.CurrentVersion)
                {
                    report.Errors.Add("Data/" + relative + " : version " + version + " plus récente que ce code (" + DataSchema.CurrentVersion + ")");
                    continue;
                }

                string folder = Path.GetDirectoryName(relative).Replace('\\', '/');
                if (folder == ArchetypesFolder) MigrateClub(data, path, relative, json, dryRun, report);
                else if (folder == "players" || folder == "staff") MigratePersonInPlace(path, "Data/" + relative, json, folder == "players", dryRun, report, backup: false);
                else if (folder == EcosystemsFolder) MigrateEcosystemInPlace(path, "Data/" + relative, json, dryRun, report, backup: false);
                else AddVersionInPlace(path, "Data/" + relative, text, dryRun, report, backup: false);
            }

            string archetypes = Path.Combine(data, "teams", "archetypes");
            if (!dryRun && Directory.Exists(archetypes) && Directory.GetFileSystemEntries(archetypes).Length == 0)
            {
                Directory.Delete(archetypes);
                report.Changes.Add("Data/" + ArchetypesFolder + "/ : dossier vide supprimé");
            }
        }

        private static void MigrateClub(string data, string path, string relative, JObject json, bool dryRun, MigrationReport report)
        {
            JObject organization;
            try
            {
                string circuit = Required(json, "currentCircuitId").Value<string>();
                DateTime? start = FirstEcosystemStart(data, circuit);
                if (start == null) throw new InvalidDataException("aucun écosystème ne contient le circuit " + circuit);
                organization = ClubProfileToOrganization(json, start.Value);
            }
            catch (Exception e) when (e is InvalidDataException || e is FormatException || e is InvalidCastException || e is ArgumentException)
            {
                report.Errors.Add("Data/" + relative + " : " + e.Message);
                return;
            }

            string id = organization["id"].Value<string>();
            string target = Path.Combine(data, "teams", id + ".json");
            if (File.Exists(target))
            {
                report.Errors.Add("Data/" + relative + " : Data/teams/" + id + ".json existe déjà");
                return;
            }

            report.Changes.Add("Data/" + relative + " → Data/teams/" + id + ".json (ClubProfile → Organization)");
            if (dryRun) return;
            DataJsonWriter.WriteFile(target, DataJsonWriter.Format(organization));
            File.Delete(path);
        }

        private static void MigratePacks(string packs, bool dryRun, MigrationReport report)
        {
            foreach (var path in JsonDataLoader.JsonFiles(packs))
            {
                string name = Path.GetFileName(path);
                if (!TryReadVersion(path, name, report, out _, out JObject json, out int version)) continue;
                if (version != 0 || json["names"] == null)
                {
                    report.Errors.Add("UserData/packs/" + name + " : fichier isolé qui n'est pas un pack de noms de la version 0 ; à ranger dans un dossier de pack");
                    continue;
                }

                MigrateFlatNamePack(packs, path, name, json, dryRun, report);
            }

            var directories = Directory.GetDirectories(packs);
            Array.Sort(directories, StringComparer.Ordinal);
            foreach (var directory in directories)
            {
                foreach (var path in JsonFilesRecursive(directory))
                {
                    string relative = "UserData/packs/" + Path.GetFileName(directory) + "/" + Relative(directory, path);
                    if (!TryReadVersion(path, relative, report, out string text, out _, out int version)) continue;
                    if (version == DataSchema.CurrentVersion) continue;
                    if (version > DataSchema.CurrentVersion) report.Errors.Add(relative + " : version " + version + " plus récente que ce code (" + DataSchema.CurrentVersion + ")");
                    else
                    {
                        string inPack = Relative(directory, path);
                        int slash = inPack.IndexOf('/');
                        string folder = slash > 0 ? inPack.Substring(0, slash) : string.Empty;
                        bool person = (folder == "players" || folder == "staff") && slash == inPack.LastIndexOf('/');
                        if (person) MigratePersonInPlace(path, relative, JsonDataLoader.ParseObject(text, path), folder == "players", dryRun, report, backup: true);
                        else AddVersionInPlace(path, relative, text, dryRun, report, backup: true);
                    }
                }
            }
        }

        private static void MigrateFlatNamePack(string packs, string path, string name, JObject json, bool dryRun, MigrationReport report)
        {
            (JObject manifest, JObject names) pack;
            try
            {
                pack = NamePackToFolderPack(json);
            }
            catch (Exception e) when (e is InvalidDataException || e is FormatException || e is InvalidCastException || e is ArgumentException)
            {
                report.Errors.Add("UserData/packs/" + name + " : " + e.Message);
                return;
            }

            string id = pack.manifest["id"].Value<string>();
            string folder = Path.Combine(packs, id);
            if (!EM.Sim.Core.Common.DataIds.IsValid(id) || Directory.Exists(folder) || File.Exists(path + BackupSuffix))
            {
                report.Errors.Add("UserData/packs/" + name + " : identifiant invalide, dossier « " + id + " » ou copie de sauvegarde déjà présents");
                return;
            }

            report.Changes.Add("UserData/packs/" + name + " → UserData/packs/" + id + "/ (pack.json et names/" + id + ".json ; copie " + name + BackupSuffix + ")");
            if (dryRun) return;
            File.Copy(path, path + BackupSuffix);
            DataJsonWriter.WriteFile(Path.Combine(folder, "pack.json"), DataJsonWriter.Format(pack.manifest));
            DataJsonWriter.WriteFile(Path.Combine(folder, "names", id + ".json"), DataJsonWriter.Format(pack.names));
            File.Delete(path);
        }

        /// <summary>
        /// Fiche de joueur ou de staff de la version 0 → version 1 (ADR-040) : l'occupation et les langues du profil passent
        /// dans « details » (provenance du profil recopiée) ; le profil d'un staff, qui ne portait que les langues, disparaît.
        /// « schemaVersion » ouvre le fichier.
        /// </summary>
        public static JObject PersonToVersion1(JObject person, bool isPlayer)
        {
            var result = new JObject { ["schemaVersion"] = DataSchema.CurrentVersion };
            foreach (var property in person.Properties())
            {
                if (property.Name == "schemaVersion") continue;
                if (property.Name != "profile" || !(property.Value is JObject profile))
                {
                    result[property.Name] = property.Value.DeepClone();
                    continue;
                }

                var kept = new JObject();
                var details = new JObject();
                foreach (var field in profile.Properties())
                {
                    bool moved = field.Name == "languages" || (isPlayer && field.Name == "occupation");
                    if (moved || field.Name == "provenance") details[field.Name] = field.Value.DeepClone();
                    if (isPlayer && !moved) kept[field.Name] = field.Value.DeepClone();
                }

                bool hasContent = (details["languages"] is JArray languages && languages.Count > 0) ||
                    (details["occupation"] != null && details["occupation"].Type != JTokenType.Null);
                if (isPlayer) result["profile"] = kept;
                if (hasContent) result["details"] = details;
            }

            return result;
        }

        /// <summary>
        /// Écosystème de la version 0 → version 1 (ADR-041) : chaque palier et circuit reçoit « nameProvenance » en Design
        /// (« libellé neutre d'avant l'ADR-041 ») s'il n'en a pas ; « schemaVersion » ouvre le fichier.
        /// </summary>
        public static JObject EcosystemToVersion1(JObject ecosystem)
        {
            var result = new JObject { ["schemaVersion"] = DataSchema.CurrentVersion };
            foreach (var property in ecosystem.Properties())
            {
                if (property.Name == "schemaVersion") continue;
                JToken value = property.Value.DeepClone();
                if ((property.Name == "tiers" || property.Name == "circuits") && value is JArray entries)
                {
                    foreach (var entry in entries)
                    {
                        if (entry is JObject item && item["nameProvenance"] == null)
                        {
                            item["nameProvenance"] = new JObject
                            {
                                ["status"] = "Design",
                                ["sources"] = new JArray(),
                                ["notes"] = NeutralNameNotes,
                            };
                        }
                    }
                }

                result[property.Name] = value;
            }

            return result;
        }

        private static void MigrateEcosystemInPlace(string path, string label, JObject json, bool dryRun, MigrationReport report, bool backup)
        {
            JObject migrated = EcosystemToVersion1(json);
            report.Changes.Add(label + " : schemaVersion " + DataSchema.CurrentVersion + " ajouté, nameProvenance (Design) ajouté aux paliers et circuits");
            if (dryRun) return;
            if (backup) File.Copy(path, path + BackupSuffix, true);
            DataJsonWriter.WriteFile(path, DataJsonWriter.Format(migrated));
        }

        private static void MigratePersonInPlace(string path, string label, JObject json, bool isPlayer, bool dryRun, MigrationReport report, bool backup)
        {
            JObject migrated = PersonToVersion1(json, isPlayer);
            report.Changes.Add(label + " : schemaVersion " + DataSchema.CurrentVersion + " ajouté, occupation et langues déplacées dans details");
            if (dryRun) return;
            if (backup) File.Copy(path, path + BackupSuffix, true);
            DataJsonWriter.WriteFile(path, DataJsonWriter.Format(migrated));
        }

        private static void AddVersionInPlace(string path, string label, string text, bool dryRun, MigrationReport report, bool backup)
        {
            string migrated = InsertSchemaVersion(text);
            try
            {
                if (JsonDataLoader.ReadSchemaVersion(JsonDataLoader.ParseObject(migrated, path), path) != DataSchema.CurrentVersion)
                {
                    report.Errors.Add(label + " : version introuvable après migration");
                    return;
                }
            }
            catch (InvalidDataException e)
            {
                report.Errors.Add(label + " : " + e.Message);
                return;
            }

            report.Changes.Add(label + " : schemaVersion " + DataSchema.CurrentVersion + " ajouté");
            if (dryRun) return;
            if (backup) File.Copy(path, path + BackupSuffix, true);
            DataJsonWriter.WriteFile(path, migrated);
        }

        private static bool TryReadVersion(string path, string label, MigrationReport report, out string text, out JObject json, out int version)
        {
            text = null;
            try
            {
                text = File.ReadAllText(path);
                json = JsonDataLoader.ParseObject(text, path);
                version = JsonDataLoader.ReadSchemaVersion(json, path);
                return true;
            }
            catch (Exception e) when (e is IOException || e is InvalidDataException || e is OverflowException || e is InvalidCastException || e is UnauthorizedAccessException)
            {
                report.Errors.Add(label + " : " + e.Message);
                json = null;
                version = -1;
                return false;
            }
        }

        /// <summary>Début du premier écosystème de Data/world/ecosystems/ qui contient ce circuit ; null s'il n'y en a pas.</summary>
        private static DateTime? FirstEcosystemStart(string data, string circuitId)
        {
            DateTime? earliest = null;
            foreach (var path in JsonDataLoader.JsonFiles(Path.Combine(data, "world", "ecosystems")))
            {
                JObject ecosystem = JsonDataLoader.ParseObject(File.ReadAllText(path), path);
                if (!(ecosystem["circuits"] is JArray circuits)) continue;
                bool contains = false;
                foreach (var circuit in circuits)
                {
                    if ((string)circuit["id"] == circuitId) contains = true;
                }

                if (!contains) continue;
                DateTime start = DateTime.ParseExact((string)ecosystem["validFrom"], "yyyy-MM-dd", CultureInfo.InvariantCulture);
                if (earliest == null || start < earliest.Value) earliest = start;
            }

            return earliest;
        }

        private static JToken Required(JObject json, string field)
        {
            JToken value = json[field];
            if (value == null || value.Type == JTokenType.Null) throw new InvalidDataException("champ « " + field + " » manquant");
            return value;
        }

        private static string Year(int year) => year.ToString("D4", CultureInfo.InvariantCulture);

        private static List<string> JsonFilesRecursive(string directory)
        {
            var files = new List<string>(Directory.GetFiles(directory, "*.json", SearchOption.AllDirectories));
            files.Sort(StringComparer.Ordinal);
            return files;
        }

        private static string Relative(string root, string path)
        {
            string full = Path.GetFullPath(path);
            string prefix = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            string relative = full.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ? full.Substring(prefix.Length) : Path.GetFileName(path);
            return relative.Replace('\\', '/');
        }
    }
}
