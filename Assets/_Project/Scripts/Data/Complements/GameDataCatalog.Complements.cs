using System;
using System.Collections.Generic;
using System.IO;
using EM.Data.Json;
using EM.Data.Validation;
using EM.Sim.Core.Common;
using EM.Sim.Core.Competition;
using EM.Sim.Core.Organizations;
using EM.Sim.Core.People;

namespace EM.Data
{
    /// <summary>
    /// Compléments de pack (ADR-040) : lecture des dossiers complements/ d'un pack Real, puis fusion dans les entités
    /// réelles de Data/, après les packs et avant les validateurs. Tout problème va dans PackIssues (« pack P : complément
    /// joueur X : … »), jamais dans Errors ; les messages ne citent que des identifiants et des noms de champ, jamais une
    /// valeur d'un bloc privé.
    /// </summary>
    public sealed partial class GameDataCatalog
    {
        private const string ComplementsFolder = "complements";
        private const string PlayerComplementFolder = "players";
        private const string StaffComplementFolder = "staff";
        private const string OrganizationComplementFolder = "teams";
        private const string ComplementDiscarded = " ; complément écarté";
        private const string ComplementContractDiscarded = " ; contrat écarté";
        private const string ComplementBlockDiscarded = " ; bloc écarté";

        private enum ComplementKind
        {
            Player,
            Staff,
            Organization,
        }

        private sealed class PendingComplement
        {
            public PendingComplement(PackManifest pack, ComplementKind kind, string path, IDataEntity value)
            {
                Pack = pack;
                Kind = kind;
                Path = path;
                Value = value;
            }

            public PackManifest Pack { get; }
            public ComplementKind Kind { get; }
            public string Path { get; }
            public IDataEntity Value { get; }
            public string FileId => System.IO.Path.GetFileNameWithoutExtension(Path);
        }

        /// <summary>Compléments lus, dans l'ordre : packs demandés, dossiers players, staff, teams, fichiers par nom ordinal.</summary>
        private readonly List<PendingComplement> _pendingComplements = new List<PendingComplement>();

        /// <summary>Entités de Data/ en erreur à la lecture : « Type|id ». Un complément ne s'y applique pas.</summary>
        private readonly HashSet<string> _baseErrorIds = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>Index propre des compléments (ils ne passent jamais par Register) : « genre|id » vers le pack.</summary>
        private readonly Dictionary<string, string> _complementIndex = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>Cibles qui ont reçu un complément : « Type|id » vers le pack (table ComplementSource de l'ADR-040).</summary>
        private readonly Dictionary<string, string> _complementSources = new Dictionary<string, string>(StringComparer.Ordinal);

        private bool _complementsApplied;

        /// <summary>Comptes de la fusion des compléments, par pack réel chargé (dans l'ordre de chargement).</summary>
        public List<ComplementStats> ComplementReport { get; } = new List<ComplementStats>();

        /// <summary>Compléments dont la cible a disparu de Data/ et contrats sans correspondance, tous packs confondus.</summary>
        public int ComplementOrphanCount
        {
            get
            {
                int total = 0;
                foreach (var stats in ComplementReport) total += stats.Orphans;
                return total;
            }
        }

        /// <summary>Pack dont un complément a rempli des blocs de cette entité de Data/ ; null s'il n'y en a pas.</summary>
        internal string ComplementSourceOf<T>(string id) =>
            id != null && _complementSources.TryGetValue(typeof(T).Name + "|" + id, out var pack) ? pack : null;

        private ComplementStats StatsFor(string packId)
        {
            var found = ComplementReport.Find(s => s.PackId == packId);
            if (found != null) return found;
            found = new ComplementStats(packId);
            ComplementReport.Add(found);
            return found;
        }

        // ---------- Lecture ----------

        private void LoadComplements(string directory, PackManifest manifest)
        {
            string folder = Path.Combine(directory, ComplementsFolder);
            // Comparaison ordinale du nom réel : Directory.Exists ignore la casse sous Windows, pas le contrôle des dossiers inconnus.
            if (!Directory.Exists(folder) || Array.IndexOf(ActualFolderNames(directory), ComplementsFolder) < 0) return;
            string prefix = "pack " + manifest.Id + " : ";
            if (manifest.Kind != PackKind.Real)
            {
                PackIssues.Add(prefix + "dossier " + ComplementsFolder + " écarté : un complément n'est admis que dans un pack Real");
                return;
            }

            StatsFor(manifest.Id);
            foreach (var file in JsonDataLoader.JsonFiles(folder))
            {
                PackIssues.Add(prefix + ComplementsFolder + "/ : fichier hors d'un dossier lu, ignoré : " + Path.GetFileName(file));
            }

            var subs = Directory.GetDirectories(folder);
            Array.Sort(subs, StringComparer.Ordinal);
            foreach (var sub in subs)
            {
                switch (Path.GetFileName(sub))
                {
                    case PlayerComplementFolder:
                        LoadComplementFolder<PlayerComplement>(sub, ComplementKind.Player, "joueur", manifest);
                        break;
                    case StaffComplementFolder:
                        LoadComplementFolder<StaffComplement>(sub, ComplementKind.Staff, "staff", manifest);
                        break;
                    case OrganizationComplementFolder:
                        LoadComplementFolder<OrganizationComplement>(sub, ComplementKind.Organization, "structure", manifest);
                        break;
                    default:
                        PackIssues.Add(prefix + ComplementsFolder + "/ : dossier inconnu ignoré : " + Path.GetFileName(sub));
                        break;
                }
            }
        }

        private static string[] ActualFolderNames(string directory)
        {
            var subs = Directory.GetDirectories(directory);
            for (int i = 0; i < subs.Length; i++) subs[i] = Path.GetFileName(subs[i]);
            return subs;
        }

        private void LoadComplementFolder<T>(string directory, ComplementKind kind, string label, PackManifest manifest) where T : class, IDataEntity
        {
            // Un .json rangé plus bas que le premier niveau n'est jamais lu : un constat par sous-dossier.
            var nested = ActualFolderNames(directory);
            Array.Sort(nested, StringComparer.Ordinal);
            foreach (var name in nested)
            {
                PackIssues.Add("pack " + manifest.Id + " : " + ComplementsFolder + "/" + Path.GetFileName(directory) + "/ : dossier inconnu ignoré : " + name);
            }

            foreach (var file in JsonDataLoader.JsonFiles(directory))
            {
                try
                {
                    _pendingComplements.Add(new PendingComplement(manifest, kind, file, JsonDataLoader.LoadFile<T>(file)));
                }
                catch (Exception e) when (!(e is OutOfMemoryException))
                {
                    // Le texte de l'exception peut citer une valeur du fichier : seul son type sort.
                    PackIssues.Add("pack " + manifest.Id + " : complément " + label + " " + Path.GetFileNameWithoutExtension(file) + " : fichier illisible (" + e.GetType().Name + ")" + ComplementDiscarded);
                    StatsFor(manifest.Id).Discarded++;
                }
            }
        }

        // ---------- Fusion ----------

        /// <summary>
        /// Fusionne les compléments lus dans les entités réelles de Data/ : une seule fois par chargement, dans l'ordre des
        /// fichiers. Un bloc n'est jamais ajouté ni écrasé : le bloc visé de la cible doit être vide.
        /// </summary>
        private void ApplyComplements()
        {
            if (_complementsApplied) return;
            _complementsApplied = true;
            foreach (var pending in _pendingComplements)
            {
                switch (pending.Kind)
                {
                    case ComplementKind.Player:
                        ApplyPlayer(pending, (PlayerComplement)pending.Value);
                        break;
                    case ComplementKind.Staff:
                        ApplyStaff(pending, (StaffComplement)pending.Value);
                        break;
                    default:
                        ApplyOrganization(pending, (OrganizationComplement)pending.Value);
                        break;
                }
            }

            _pendingComplements.Clear();
        }

        private static string Prefix(PendingComplement pending, string label) =>
            "pack " + pending.Pack.Id + " : complément " + label + " " + pending.FileId + " : ";

        private void Discard(PendingComplement pending, string prefix, string reason)
        {
            PackIssues.Add(prefix + reason + ComplementDiscarded);
            StatsFor(pending.Pack.Id).Discarded++;
        }

        private T BaseEntity<T>(List<T> list, string id) where T : class, IDataEntity =>
            list.Find(e => e != null && e.Id == id && PackOf<T>(id) == null);

        /// <summary>
        /// En-tête du complément, puis sa cible dans Data/ : réelle, sans erreur de lecture, pas déjà complétée, du même
        /// jeu. Null après avoir écarté le complément entier avec son constat.
        /// </summary>
        private T ResolveTarget<T>(PendingComplement pending, string prefix, IDataEntity complement, string gameModuleId, ExternalIds externalIds, List<T> list, Func<T, ExternalIds> idsOf, Func<T, string> gameOf)
            where T : class, IOriginEntity
        {
            var header = complement.Validate();
            if (complement.Id != pending.FileId) header.Add("le fichier ne porte pas le nom de l'identifiant");
            if (header.Count > 0)
            {
                foreach (var error in header) PackIssues.Add(prefix + error);
                Discard(pending, prefix, "en-tête fautif");
                return null;
            }

            string indexKey = pending.Kind + "|" + complement.Id;
            if (_complementIndex.ContainsKey(indexKey))
            {
                Discard(pending, prefix, "identifiant de complément déjà pris");
                return null;
            }

            _complementIndex[indexKey] = pending.Pack.Id;

            string id = complement.Id;
            var target = BaseEntity(list, id);
            if (target == null)
            {
                if (OtherTypeHasBaseId(pending.Kind, id))
                {
                    Discard(pending, prefix, "cible d'un autre type que ce complément");
                    return null;
                }

                string renamed = null;
                if (externalIds != null && !externalIds.IsEmpty)
                {
                    foreach (var entity in list)
                    {
                        if (entity == null || PackOf<T>(entity.Id) != null) continue;
                        var ids = idsOf(entity);
                        if (ids != null && !ids.IsEmpty && string.Equals(ids.Liquipedia, externalIds.Liquipedia, StringComparison.Ordinal))
                        {
                            renamed = entity.Id;
                            break;
                        }
                    }
                }

                StatsFor(pending.Pack.Id).Orphans++;
                Discard(pending, prefix, renamed != null ? "cible renommée en " + renamed + " (aucune application automatique)" : "cible absente de Data/");
                return null;
            }

            if (target.Origin != EntityOrigin.Real)
            {
                Discard(pending, prefix, "cible fictive : un complément ne vise qu'une entité réelle");
                return null;
            }

            if (_baseErrorIds.Contains(typeof(T).Name + "|" + id))
            {
                Discard(pending, prefix, "cible en erreur dans Data/");
                return null;
            }

            if (_complementSources.ContainsKey(typeof(T).Name + "|" + id))
            {
                Discard(pending, prefix, "cible déjà complétée");
                return null;
            }

            if (!string.Equals(gameOf(target), gameModuleId, StringComparison.Ordinal))
            {
                Discard(pending, prefix, "jeu différent de celui de la cible");
                return null;
            }

            var targetIds = idsOf(target);
            if (externalIds != null && !externalIds.IsEmpty && targetIds != null && !targetIds.IsEmpty &&
                !string.Equals(externalIds.Liquipedia, targetIds.Liquipedia, StringComparison.Ordinal))
            {
                Discard(pending, prefix, "identifiant externe différent de celui de la cible");
                return null;
            }

            return target;
        }

        private bool OtherTypeHasBaseId(ComplementKind kind, string id)
        {
            if (kind != ComplementKind.Player && BaseEntity(Players, id) != null) return true;
            if (kind != ComplementKind.Staff && BaseEntity(Staff, id) != null) return true;
            if (kind != ComplementKind.Organization && BaseEntity(Organizations, id) != null) return true;
            return BaseEntity(Tournaments, id) != null;
        }

        private void RefuseBlock(PendingComplement pending, string prefix, string block, string reason)
        {
            PackIssues.Add(prefix + block + " : " + reason + ComplementBlockDiscarded);
            StatsFor(pending.Pack.Id).BlocksRefused++;
        }

        private void RefuseContract(PendingComplement pending, string prefix, int index, string reason)
        {
            PackIssues.Add(prefix + "contrat n°" + (index + 1) + " : " + reason + ComplementContractDiscarded);
            StatsFor(pending.Pack.Id).BlocksRefused++;
        }

        private static bool AllHaveProvenance<T>(List<T> blocks, Func<T, Provenance> provenanceOf) where T : class
        {
            foreach (var block in blocks)
            {
                if (block == null || provenanceOf(block) == null) return false;
            }

            return true;
        }

        private const string OwnProvenanceMissing = "provenance propre manquante (jamais héritée de celle du fichier)";
        private const string TargetBlockNotEmpty = "le bloc de la cible n'est pas vide (aucun ajout, aucun écrasement)";

        /// <summary>Annule les blocs, valide la cible fusionnée ; true si le complément est gardé. Le marquage se fait à l'appelant.</summary>
        private bool Finish<T>(PendingComplement pending, string prefix, T target, List<Action> undo, int blocks, List<string> extraProblems)
            where T : class, IDataEntity
        {
            var stats = StatsFor(pending.Pack.Id);
            if (blocks == 0)
            {
                Discard(pending, prefix, "aucun bloc fusionné");
                return false;
            }

            var errors = target.Validate();
            errors.AddRange(extraProblems);
            if (errors.Count > 0)
            {
                for (int i = undo.Count - 1; i >= 0; i--) undo[i]();
                foreach (var error in errors) PackIssues.Add(prefix + error);
                Discard(pending, prefix, "la cible fusionnée est invalide, tous les blocs sont annulés");
                return false;
            }

            ComplementGuard.MarkComplemented(target);
            _complementSources[typeof(T).Name + "|" + target.Id] = pending.Pack.Id;
            stats.Applied++;
            stats.Blocks += blocks;
            return true;
        }

        private void ApplyPlayer(PendingComplement pending, PlayerComplement complement)
        {
            string prefix = Prefix(pending, "joueur");
            var target = ResolveTarget(pending, prefix, complement, complement.GameModuleId, complement.ExternalIds, Players, p => p.ExternalIds, p => p.GameModuleId);
            if (target == null) return;
            var undo = new List<Action>();
            int blocks = 0;

            if (complement.Ratings.Count > 0)
            {
                if (target.Ratings.Count > 0) RefuseBlock(pending, prefix, "ratings", TargetBlockNotEmpty);
                else if (!AllHaveProvenance(complement.Ratings, r => r.Provenance)) RefuseBlock(pending, prefix, "ratings", OwnProvenanceMissing);
                else
                {
                    target.Ratings.AddRange(complement.Ratings);
                    undo.Add(() => target.Ratings.Clear());
                    blocks++;
                }
            }

            if (complement.Personality != null)
            {
                if (target.Personality != null) RefuseBlock(pending, prefix, "personality", TargetBlockNotEmpty);
                else if (complement.Personality.Provenance == null) RefuseBlock(pending, prefix, "personality", OwnProvenanceMissing);
                else
                {
                    target.Personality = complement.Personality;
                    undo.Add(() => target.Personality = null);
                    blocks++;
                }
            }

            if (complement.Temperament != null)
            {
                if (target.Temperament != null) RefuseBlock(pending, prefix, "temperament", TargetBlockNotEmpty);
                else if (complement.Temperament.Provenance == null) RefuseBlock(pending, prefix, "temperament", OwnProvenanceMissing);
                else
                {
                    target.Temperament = complement.Temperament;
                    undo.Add(() => target.Temperament = null);
                    blocks++;
                }
            }

            if (complement.Details != null)
            {
                if (target.Details != null) RefuseBlock(pending, prefix, "details", TargetBlockNotEmpty);
                else if (complement.Details.Provenance == null) RefuseBlock(pending, prefix, "details", OwnProvenanceMissing);
                else
                {
                    target.Details = complement.Details;
                    undo.Add(() => target.Details = null);
                    blocks++;
                }
            }

            for (int i = 0; i < complement.Contracts.Count; i++)
            {
                if (ApplyPlayerContract(pending, prefix, target, complement.Contracts[i], i, undo)) blocks++;
            }

            Finish(pending, prefix, target, undo, blocks, new List<string>());
        }

        private bool ApplyPlayerContract(PendingComplement pending, string prefix, Player target, PlayerContractEntry entry, int index, List<Action> undo)
        {
            if (entry == null)
            {
                RefuseContract(pending, prefix, index, "entrée vide");
                return false;
            }

            if (!string.IsNullOrWhiteSpace(entry.OrganizationName))
            {
                RefuseContract(pending, prefix, index, "appartenance hors du monde simulé : un contrat y est sans objet");
                return false;
            }

            if (string.IsNullOrWhiteSpace(entry.OrganizationId) || !entry.ValidFrom.IsSet)
            {
                RefuseContract(pending, prefix, index, "structure ou début de l'appartenance manquant");
                return false;
            }

            if (entry.Contract == null || entry.Contract.Provenance == null)
            {
                RefuseContract(pending, prefix, index, entry.Contract == null ? "contrat manquant" : OwnProvenanceMissing);
                return false;
            }

            var matches = new List<PlayerMembership>();
            foreach (var membership in target.Memberships)
            {
                if (membership == null || !string.Equals(membership.OrganizationId, entry.OrganizationId, StringComparison.Ordinal)) continue;
                if (!membership.ValidFrom.Equals(entry.ValidFrom)) continue;
                if (entry.Status != null && membership.Status != entry.Status.Value) continue;
                matches.Add(membership);
            }

            if (matches.Count == 0)
            {
                StatsFor(pending.Pack.Id).Orphans++;
                RefuseContract(pending, prefix, index, "aucune appartenance ne correspond (structure, début à précision égale, statut)");
                return false;
            }

            if (matches.Count > 1)
            {
                RefuseContract(pending, prefix, index, "plusieurs appartenances correspondent (préciser le statut)");
                return false;
            }

            var match = matches[0];
            if (match.Contract != null)
            {
                RefuseContract(pending, prefix, index, "l'appartenance porte déjà un contrat");
                return false;
            }

            if (ExpiresBeforeStart(entry.Contract, entry.ValidFrom))
            {
                RefuseContract(pending, prefix, index, "fin de contrat antérieure au début de l'appartenance");
                return false;
            }

            match.Contract = entry.Contract;
            undo.Add(() => match.Contract = null);
            return true;
        }

        private void ApplyStaff(PendingComplement pending, StaffComplement complement)
        {
            string prefix = Prefix(pending, "staff");
            var target = ResolveTarget(pending, prefix, complement, complement.GameModuleId, complement.ExternalIds, Staff, p => p.ExternalIds, p => p.GameModuleId);
            if (target == null) return;
            var undo = new List<Action>();
            int blocks = 0;

            if (complement.Ratings.Count > 0)
            {
                if (target.Ratings.Count > 0) RefuseBlock(pending, prefix, "ratings", TargetBlockNotEmpty);
                else if (!AllHaveProvenance(complement.Ratings, r => r.Provenance)) RefuseBlock(pending, prefix, "ratings", OwnProvenanceMissing);
                else
                {
                    target.Ratings.AddRange(complement.Ratings);
                    undo.Add(() => target.Ratings.Clear());
                    blocks++;
                }
            }

            if (complement.Personality != null)
            {
                if (target.Personality != null) RefuseBlock(pending, prefix, "personality", TargetBlockNotEmpty);
                else if (complement.Personality.Provenance == null) RefuseBlock(pending, prefix, "personality", OwnProvenanceMissing);
                else
                {
                    target.Personality = complement.Personality;
                    undo.Add(() => target.Personality = null);
                    blocks++;
                }
            }

            if (complement.Details != null)
            {
                if (target.Details != null) RefuseBlock(pending, prefix, "details", TargetBlockNotEmpty);
                else if (complement.Details.Provenance == null) RefuseBlock(pending, prefix, "details", OwnProvenanceMissing);
                else
                {
                    target.Details = complement.Details;
                    undo.Add(() => target.Details = null);
                    blocks++;
                }
            }

            for (int i = 0; i < complement.Contracts.Count; i++)
            {
                if (ApplyStaffContract(pending, prefix, target, complement.Contracts[i], i, undo)) blocks++;
            }

            Finish(pending, prefix, target, undo, blocks, new List<string>());
        }

        private bool ApplyStaffContract(PendingComplement pending, string prefix, StaffMember target, StaffContractEntry entry, int index, List<Action> undo)
        {
            if (entry == null)
            {
                RefuseContract(pending, prefix, index, "entrée vide");
                return false;
            }

            if (!string.IsNullOrWhiteSpace(entry.OrganizationName))
            {
                RefuseContract(pending, prefix, index, "poste hors du monde simulé : un contrat y est sans objet");
                return false;
            }

            if (string.IsNullOrWhiteSpace(entry.OrganizationId) || !entry.ValidFrom.IsSet)
            {
                RefuseContract(pending, prefix, index, "structure ou début du poste manquant");
                return false;
            }

            if (entry.Contract == null || entry.Contract.Provenance == null)
            {
                RefuseContract(pending, prefix, index, entry.Contract == null ? "contrat manquant" : OwnProvenanceMissing);
                return false;
            }

            var matches = new List<StaffAssignment>();
            foreach (var position in target.Positions)
            {
                if (position == null || !string.Equals(position.OrganizationId, entry.OrganizationId, StringComparison.Ordinal)) continue;
                if (position.Position != entry.Position || !position.ValidFrom.Equals(entry.ValidFrom)) continue;
                matches.Add(position);
            }

            if (matches.Count == 0)
            {
                StatsFor(pending.Pack.Id).Orphans++;
                RefuseContract(pending, prefix, index, "aucun poste ne correspond (structure, poste, début à précision égale)");
                return false;
            }

            if (matches.Count > 1)
            {
                RefuseContract(pending, prefix, index, "plusieurs postes correspondent (même structure, même poste, même début)");
                return false;
            }

            var match = matches[0];
            if (match.Contract != null)
            {
                RefuseContract(pending, prefix, index, "le poste porte déjà un contrat");
                return false;
            }

            if (ExpiresBeforeStart(entry.Contract, entry.ValidFrom))
            {
                RefuseContract(pending, prefix, index, "fin de contrat antérieure au début du poste");
                return false;
            }

            match.Contract = entry.Contract;
            undo.Add(() => match.Contract = null);
            return true;
        }

        /// <summary>Fin certainement antérieure au début : quelle que soit la lecture des dates partielles.</summary>
        private static bool ExpiresBeforeStart(ContractTerms contract, PartialDate validFrom) =>
            contract.Expires != null && contract.Expires.Value.IsSet && contract.Expires.Value.LatestExclusive.AddDays(-1) < validFrom.Earliest;

        private void ApplyOrganization(PendingComplement pending, OrganizationComplement complement)
        {
            string prefix = Prefix(pending, "structure");
            var target = ResolveTarget(pending, prefix, complement, complement.GameModuleId, complement.ExternalIds, Organizations, p => p.ExternalIds, p => p.GameModuleId);
            if (target == null) return;
            var undo = new List<Action>();
            int blocks = 0;

            if (complement.Snapshots.Count > 0)
            {
                if (target.Snapshots.Count > 0) RefuseBlock(pending, prefix, "snapshots", TargetBlockNotEmpty);
                else if (!AllHaveProvenance(complement.Snapshots, s => s.Provenance)) RefuseBlock(pending, prefix, "snapshots", OwnProvenanceMissing);
                else
                {
                    target.Snapshots.AddRange(complement.Snapshots);
                    undo.Add(() => target.Snapshots.Clear());
                    blocks++;
                }
            }

            // Circuit et écosystème des instantanés de cette cible ; la région absente est un problème de Data/, que les validateurs signalent.
            var extra = new List<string>();
            if (blocks > 0 && !string.IsNullOrWhiteSpace(target.RegionId) && Ecosystems.Exists(e => e.RegionIds.Contains(target.RegionId)))
            {
                extra.AddRange(DataValidator.SnapshotProblems(this, target));
            }

            Finish(pending, prefix, target, undo, blocks, extra);
        }
    }
}
