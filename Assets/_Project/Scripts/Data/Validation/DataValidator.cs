using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using EM.Data.Json;
using EM.Sim.Core.Common;
using EM.Sim.Core.Competition;
using EM.Sim.Core.Organizations;
using EM.Sim.Core.People;
using EM.Sim.Games.CounterStrike.Meta;
using Newtonsoft.Json.Linq;

namespace EM.Data.Validation
{
    /// <summary>
    /// Contrôles entre fichiers sur un catalogue chargé (DATA_SCHEMA, section Validateurs) : références, dates
    /// impossibles, chevauchements, une année de WorldParams par jeu, garde contre la fuite de noms réels dans Data/.
    /// Appelé à la fin de <see cref="GameDataCatalog.Load(string, IEnumerable{string})"/> (ADR-038). Un problème d'une
    /// entité du jeu de base va dans Errors (bloquant), un doute (dates imprécises) dans Warnings. Tout ce qui touche une
    /// entité de pack va dans PackIssues (non bloquant), doutes préfixés « doute : » : Errors et Warnings ne citent jamais
    /// l'identifiant ni le nom d'une entité de pack. Une fiche de pack dont une référence (structure, joueur) est
    /// introuvable ou hors de portée est écartée, puis les références sont recontrôlées jusqu'au point fixe ; une date
    /// impossible ou un chevauchement la laisse chargée. Aucune horloge : le dernier instantané d'une structure vaut
    /// jusqu'à la fin des écosystèmes connus, borné par sa vie certaine.
    /// </summary>
    public static class DataValidator
    {
        public static void Validate(GameDataCatalog catalog, string projectRoot)
        {
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));
            var run = new Run(catalog);
            run.References();
            run.OrganizationSnapshots();
            run.ImpossibleDates();
            run.Overlaps();
            run.WorldParamsYears();
            if (projectRoot != null) run.LeakGuard(ProjectPaths.DataDirectory(projectRoot));
        }

        private sealed class Run
        {
            /// <summary>Longueur minimale d'un nom pour la garde : en dessous, trop de mots courants.</summary>
            private const int MinTermLength = 4;

            /// <summary>Champs de nom des fichiers de Data/ (clés JSON) que la garde compare ; rien d'autre n'est lu.</summary>
            private static readonly HashSet<string> NameKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "defaultName", "shortName", "aliases", "nickname", "givenName", "familyName", "organizationName",
            };

            private readonly GameDataCatalog _catalog;
            private readonly Dictionary<string, Organization> _organizations = new Dictionary<string, Organization>();
            private readonly Dictionary<string, Player> _players = new Dictionary<string, Player>();

            /// <summary>Fiches de pack écartées par cette passe : « o|id » ou « p|id » vers le pack d'origine.</summary>
            private readonly Dictionary<string, string> _gone = new Dictionary<string, string>();

            public Run(GameDataCatalog catalog)
            {
                _catalog = catalog;
                foreach (var organization in catalog.Organizations)
                {
                    if (organization?.Id != null) _organizations[organization.Id] = organization;
                }

                foreach (var player in catalog.Players)
                {
                    if (player?.Id != null) _players[player.Id] = player;
                }
            }

            // ---------- Rapport ----------

            private void Problem(string source, string label, string message)
            {
                if (source == null) _catalog.Errors.Add(label + " : " + message);
                else _catalog.PackIssues.Add("pack " + source + " : " + label + " : " + message);
            }

            private void Doubt(string source, string label, string message)
            {
                if (source == null) _catalog.Warnings.Add(label + " : " + message);
                else _catalog.PackIssues.Add("pack " + source + " : " + label + " : doute : " + message);
            }

            /// <summary>Packs dont dépend un pack, directement ou non (un cycle ne boucle pas).</summary>
            private HashSet<string> Dependencies(string packId)
            {
                var result = new HashSet<string>();
                var pending = new Stack<string>();
                pending.Push(packId);
                while (pending.Count > 0)
                {
                    string current = pending.Pop();
                    var manifest = _catalog.Packs.Find(p => p.Id == current);
                    if (manifest == null) continue;
                    foreach (var dependency in manifest.DependsOn)
                    {
                        if (dependency != null && result.Add(dependency)) pending.Push(dependency);
                    }
                }

                return result;
            }

            /// <summary>Une entité voit le jeu de base, son propre pack et les packs de son dependsOn.</summary>
            private bool Visible(string source, string targetSource)
            {
                if (targetSource == null || targetSource == source) return true;
                return source != null && Dependencies(source).Contains(targetSource);
            }

            // ---------- Références entre entités (une fiche de pack fautive est écartée) ----------

            /// <summary>Référence fautive d'une entité vers une structure ou un joueur.</summary>
            private sealed class RefIssue
            {
                public IDataEntity Entity;
                public string Source;
                public string Label;
                public string Message;

                /// <summary>Entité du jeu de base qui vise une entité de pack : détail (avec l'id visé), pour PackIssues seulement.</summary>
                public string Detail;
            }

            private void EntityRef(List<RefIssue> issues, IDataEntity entity, string source, string label, string what, string kind, string id)
            {
                if (string.IsNullOrWhiteSpace(id)) return;
                bool organization = kind == "organisation";
                string key = (organization ? "o|" : "p|") + id;
                bool exists = organization ? _organizations.ContainsKey(id) : _players.ContainsKey(id);
                string targetSource = null;
                bool discarded = false;
                if (exists) targetSource = organization ? _catalog.PackOf<Organization>(id) : _catalog.PackOf<Player>(id);
                else if (_gone.TryGetValue(key, out var from))
                {
                    targetSource = from;
                    discarded = true;
                }
                else
                {
                    issues.Add(new RefIssue { Entity = entity, Source = source, Label = label, Message = what + " : " + kind + " introuvable : " + id });
                    return;
                }

                if (!Visible(source, targetSource))
                {
                    if (source == null)
                    {
                        issues.Add(new RefIssue
                        {
                            Entity = entity,
                            Source = null,
                            Label = label,
                            Message = what + " : " + kind + " d'un pack, hors de portée du jeu de base",
                            Detail = "jeu de base : " + label + " : " + what + " : " + kind + " " + id + " du pack " + targetSource + " hors de portée",
                        });
                    }
                    else
                    {
                        issues.Add(new RefIssue { Entity = entity, Source = source, Label = label, Message = what + " : " + kind + " " + id + " hors de portée (ni le jeu de base, ni ce pack, ni un pack de son dependsOn)" });
                    }
                }
                else if (discarded)
                {
                    issues.Add(new RefIssue { Entity = entity, Source = source, Label = label, Message = what + " : " + kind + " " + id + " écartée (fiche fautive de son pack)" });
                }
            }

            private List<RefIssue> EntityReferenceIssues()
            {
                var issues = new List<RefIssue>();
                foreach (var organization in _catalog.Organizations)
                {
                    if (organization == null) continue;
                    string source = _catalog.PackOf<Organization>(organization.Id);
                    if (organization.ParentOrganizationId != null)
                    {
                        EntityRef(issues, organization, source, "organisation " + organization.Id, "structure mère", "organisation", organization.ParentOrganizationId);
                    }
                }

                foreach (var player in _catalog.Players)
                {
                    if (player == null) continue;
                    string source = _catalog.PackOf<Player>(player.Id);
                    foreach (var membership in player.Memberships)
                    {
                        if (membership == null) continue;
                        EntityRef(issues, player, source, "joueur " + player.Id, "appartenance (" + membership.ValidFrom + ")", "organisation", membership.OrganizationId);
                    }
                }

                foreach (var staff in _catalog.Staff)
                {
                    if (staff == null) continue;
                    string source = _catalog.PackOf<StaffMember>(staff.Id);
                    string label = "staff " + staff.Id;
                    EntityRef(issues, staff, source, label, "joueur lié", "joueur", staff.PlayerId);
                    foreach (var position in staff.Positions)
                    {
                        if (position == null) continue;
                        EntityRef(issues, staff, source, label, "poste (" + position.ValidFrom + ")", "organisation", position.OrganizationId);
                    }
                }

                foreach (var tournament in _catalog.Tournaments)
                {
                    if (tournament == null) continue;
                    string source = _catalog.PackOf<Tournament>(tournament.Id);
                    string label = "tournoi " + tournament.Id;
                    foreach (var participant in tournament.Participants)
                    {
                        if (participant != null) EntityRef(issues, tournament, source, label, "participant", "organisation", participant.OrganizationId);
                    }

                    foreach (var result in tournament.Results)
                    {
                        if (result != null) EntityRef(issues, tournament, source, label, "résultat", "organisation", result.OrganizationId);
                    }
                }

                return issues;
            }

            /// <summary>Références fautives jusqu'au point fixe : une fiche de pack fautive est écartée, ce qui peut en invalider d'autres.</summary>
            public void References()
            {
                while (true)
                {
                    var issues = EntityReferenceIssues();
                    var discard = new List<IDataEntity>();
                    foreach (var issue in issues)
                    {
                        if (issue.Source != null && !discard.Contains(issue.Entity)) discard.Add(issue.Entity);
                    }

                    if (discard.Count == 0)
                    {
                        foreach (var issue in issues)
                        {
                            _catalog.Errors.Add(issue.Label + " : " + issue.Message);
                            if (issue.Detail != null) _catalog.PackIssues.Add(issue.Detail);
                        }

                        break;
                    }

                    foreach (var entity in discard)
                    {
                        string source = null;
                        string label = null;
                        foreach (var issue in issues)
                        {
                            if (!ReferenceEquals(issue.Entity, entity)) continue;
                            source = issue.Source;
                            label = issue.Label;
                            _catalog.PackIssues.Add("pack " + source + " : " + label + " : " + issue.Message);
                        }

                        _catalog.PackIssues.Add("pack " + source + " : " + label + " : fiche écartée");
                        if (entity is Organization organization)
                        {
                            _organizations.Remove(organization.Id);
                            _gone["o|" + organization.Id] = source;
                        }
                        else if (entity is Player player)
                        {
                            _players.Remove(player.Id);
                            _gone["p|" + player.Id] = source;
                        }

                        _catalog.DiscardPackEntity(entity, source);
                    }
                }

                foreach (var tournament in _catalog.Tournaments)
                {
                    if (tournament != null) TournamentChecks(tournament);
                }

                TechnologyReferences();
                WorldParamsReferences();
                ModeAReferences();
            }

            private bool AnyEcosystemHasRegion(string regionId)
            {
                foreach (var ecosystem in _catalog.Ecosystems)
                {
                    if (ecosystem.RegionIds.Contains(regionId)) return true;
                }

                return false;
            }

            private void TournamentChecks(Tournament tournament)
            {
                string source = _catalog.PackOf<Tournament>(tournament.Id);
                string label = "tournoi " + tournament.Id;
                if (tournament.StartDate == default) return;
                string day = DatedPeriods.Day(tournament.StartDate);
                if (!string.IsNullOrWhiteSpace(tournament.CircuitId))
                {
                    int candidates = 0;
                    bool found = false;
                    foreach (var ecosystem in _catalog.Ecosystems)
                    {
                        if (!ecosystem.IsValidAt(tournament.StartDate)) continue;
                        if (tournament.RegionId != null && !ecosystem.RegionIds.Contains(tournament.RegionId)) continue;
                        candidates++;
                        if (ecosystem.Circuits.Exists(c => c != null && c.Id == tournament.CircuitId)) found = true;
                    }

                    if (candidates == 0) Problem(source, label, "aucun écosystème en vigueur le " + day + (tournament.RegionId == null ? string.Empty : " pour la région " + tournament.RegionId));
                    else if (!found) Problem(source, label, "circuit " + tournament.CircuitId + " absent des écosystèmes en vigueur le " + day);
                }

                if (tournament.MapPool.Count == 0) return;
                try
                {
                    var ruleset = _catalog.Rulesets.GetAt(tournament.StartDate);
                    if (ruleset.MapPool.Count == 0) return;
                    foreach (var map in tournament.MapPool)
                    {
                        if (!ruleset.MapPool.Contains(map)) Problem(source, label, "carte " + map + " absente du pool des règles " + ruleset.Id + " en vigueur le " + day);
                    }
                }
                catch (ArgumentOutOfRangeException)
                {
                    Problem(source, label, "aucune règle en vigueur le " + day + " : pool de cartes invérifiable");
                }
            }

            private void ModeAReferences()
            {
                foreach (var profile in _catalog.ModeAProfiles)
                {
                    if (profile == null || string.IsNullOrWhiteSpace(profile.EntryCircuitId)) continue;
                    bool found = false;
                    foreach (var ecosystem in _catalog.Ecosystems)
                    {
                        if (ecosystem.Circuits.Exists(c => c != null && c.Id == profile.EntryCircuitId)) found = true;
                    }

                    if (!found) _catalog.Errors.Add("profil " + profile.Id + " : circuit d'entrée " + profile.EntryCircuitId + " absent de tous les écosystèmes");
                }
            }

            private void TechnologyReferences()
            {
                var byId = new Dictionary<string, TacticalTechnology>();
                foreach (var technology in _catalog.Technologies)
                {
                    if (technology?.Id != null) byId[technology.Id] = technology;
                }

                foreach (var technology in _catalog.Technologies)
                {
                    if (technology == null) continue;
                    foreach (var prerequisite in technology.Prerequisites)
                    {
                        if (prerequisite != null && !byId.ContainsKey(prerequisite))
                        {
                            _catalog.Errors.Add("technologie " + technology.Id + " : prérequis introuvable : " + prerequisite);
                        }
                    }
                }

                var done = new HashSet<string>();
                foreach (var technology in _catalog.Technologies)
                {
                    if (technology?.Id != null) FindCycle(technology.Id, byId, new List<string>(), done);
                }
            }

            private void FindCycle(string id, Dictionary<string, TacticalTechnology> byId, List<string> path, HashSet<string> done)
            {
                if (done.Contains(id) || !byId.TryGetValue(id, out var technology)) return;
                int index = path.IndexOf(id);
                if (index >= 0)
                {
                    var cycle = path.GetRange(index, path.Count - index);
                    cycle.Add(id);
                    _catalog.Errors.Add("technologie " + id + " : cycle de prérequis : " + string.Join(" -> ", cycle));
                    return;
                }

                path.Add(id);
                foreach (var prerequisite in technology.Prerequisites)
                {
                    if (prerequisite != null) FindCycle(prerequisite, byId, path, done);
                }

                path.RemoveAt(path.Count - 1);
                done.Add(id);
            }

            private void WorldParamsReferences()
            {
                foreach (var world in _catalog.WorldParams)
                {
                    if (world == null) continue;
                    string label = "paramètres du monde " + world.Id;
                    bool yearInRange = world.Year >= 1 && world.Year < PartialDate.MaxYear;
                    DateTime yearStart = yearInRange ? new DateTime(world.Year, 1, 1) : DateTime.MinValue;
                    DateTime yearEnd = yearInRange ? new DateTime(world.Year + 1, 1, 1) : DateTime.MinValue;
                    foreach (var region in world.Regions)
                    {
                        if (region == null || region.RegionId == null) continue;
                        if (!AnyEcosystemHasRegion(region.RegionId))
                        {
                            _catalog.Errors.Add(label + " : région " + region.RegionId + " absente des écosystèmes");
                            continue;
                        }

                        // Seuls les écosystèmes en vigueur pendant l'année comptent : un palier disparu n'est pas accepté.
                        var tierIds = new HashSet<string>();
                        int inForce = 0;
                        foreach (var ecosystem in _catalog.Ecosystems)
                        {
                            if (!ecosystem.RegionIds.Contains(region.RegionId)) continue;
                            if (yearInRange && (ecosystem.ValidFrom >= yearEnd || (ecosystem.ValidUntil != null && ecosystem.ValidUntil.Value <= yearStart))) continue;
                            inForce++;
                            foreach (var tier in ecosystem.Tiers)
                            {
                                if (tier?.Id != null) tierIds.Add(tier.Id);
                            }
                        }

                        if (inForce == 0)
                        {
                            _catalog.Errors.Add(label + " : aucun écosystème en vigueur en " + world.Year + " pour la région " + region.RegionId);
                            continue;
                        }

                        foreach (var tier in region.Tiers)
                        {
                            if (tier?.TierId != null && !tierIds.Contains(tier.TierId))
                            {
                                _catalog.Errors.Add(label + " : palier " + tier.TierId + " absent des écosystèmes de la région " + region.RegionId + " en vigueur en " + world.Year);
                            }
                        }
                    }
                }
            }

            // ---------- Instantanés d'organisation ----------

            public void OrganizationSnapshots()
            {
                foreach (var organization in _catalog.Organizations)
                {
                    if (organization == null || string.IsNullOrWhiteSpace(organization.RegionId)) continue;
                    string source = _catalog.PackOf<Organization>(organization.Id);
                    string label = "organisation " + organization.Id;
                    if (!AnyEcosystemHasRegion(organization.RegionId))
                    {
                        Problem(source, label, "région " + organization.RegionId + " absente des écosystèmes");
                        continue;
                    }

                    // Vie certaine de la structure : du dernier jour possible de la fondation au premier jour possible de la dissolution.
                    DateTime lifeFrom = DateTime.MinValue;
                    DateTime lifeTo = DateTime.MaxValue;
                    if (organization.FoundedOn != null && organization.FoundedOn.Value.IsSet) lifeFrom = organization.FoundedOn.Value.LatestExclusive.AddDays(-1);
                    if (organization.DissolvedOn != null && organization.DissolvedOn.Value.IsSet) lifeTo = organization.DissolvedOn.Value.Earliest;
                    var snapshots = organization.Snapshots;
                    for (int i = 0; i < snapshots.Count; i++)
                    {
                        var snapshot = snapshots[i];
                        if (snapshot == null || string.IsNullOrWhiteSpace(snapshot.CircuitId)) continue;
                        DateTime from = snapshot.AsOf ?? DateTime.MinValue;
                        DateTime to = DateTime.MaxValue;
                        if (i + 1 < snapshots.Count && snapshots[i + 1]?.AsOf != null) to = snapshots[i + 1].AsOf.Value;
                        if (lifeFrom > from) from = lifeFrom;
                        if (lifeTo < to) to = lifeTo;
                        if (from >= to) continue;
                        int covering = 0;
                        foreach (var ecosystem in _catalog.Ecosystems)
                        {
                            if (!ecosystem.RegionIds.Contains(organization.RegionId)) continue;
                            if (ecosystem.ValidFrom >= to || (ecosystem.ValidUntil != null && ecosystem.ValidUntil.Value <= from)) continue;
                            covering++;
                            if (!ecosystem.Circuits.Exists(c => c != null && c.Id == snapshot.CircuitId))
                            {
                                Problem(source, label, "instantané " + Snapshots.Label(snapshot.AsOf) + " : circuit " + snapshot.CircuitId + " absent de l'écosystème " + ecosystem.Id + ", en vigueur pendant cet instantané");
                            }
                        }

                        if (covering == 0)
                        {
                            Problem(source, label, "instantané " + Snapshots.Label(snapshot.AsOf) + " : aucun écosystème de la région " + organization.RegionId + " en vigueur pendant cet instantané");
                        }
                    }
                }
            }

            // ---------- Dates impossibles ----------

            public void ImpossibleDates()
            {
                foreach (var player in _catalog.Players)
                {
                    if (player == null) continue;
                    string source = _catalog.PackOf<Player>(player.Id);
                    foreach (var membership in player.Memberships)
                    {
                        if (membership == null || !membership.ValidFrom.IsSet) continue;
                        string what = "appartenance à " + (membership.OrganizationId ?? membership.OrganizationName ?? "?") + " (" + membership.ValidFrom + ")";
                        CheckLife(source, "joueur " + player.Id, what, membership, player.Birth, membership.OrganizationId);
                    }
                }

                foreach (var staff in _catalog.Staff)
                {
                    if (staff == null) continue;
                    string source = _catalog.PackOf<StaffMember>(staff.Id);
                    foreach (var position in staff.Positions)
                    {
                        if (position == null || !position.ValidFrom.IsSet) continue;
                        string what = "poste " + position.Position + " à " + (position.OrganizationId ?? position.OrganizationName ?? "?") + " (" + position.ValidFrom + ")";
                        CheckLife(source, "staff " + staff.Id, what, position, staff.Birth, position.OrganizationId);
                    }
                }
            }

            /// <summary>Seules les impossibilités certaines, quelle que soit la lecture des dates partielles, sont signalées.</summary>
            private void CheckLife(string source, string label, string what, DatedPeriod period, Birth birth, string organizationId)
            {
                DateTime latestStart = period.ValidFrom.LatestExclusive.AddDays(-1);
                if (birth != null && birth.Date.IsSet && latestStart < birth.Date.Earliest)
                {
                    Problem(source, label, what + " : commence avant la naissance (" + birth.Date + ")");
                }

                if (string.IsNullOrWhiteSpace(organizationId) || !_organizations.TryGetValue(organizationId, out var organization)) return;
                if (organization.FoundedOn != null && organization.FoundedOn.Value.IsSet && latestStart < organization.FoundedOn.Value.Earliest)
                {
                    Problem(source, label, what + " : commence avant la fondation de la structure (" + organization.FoundedOn.Value + ")");
                }

                if (organization.DissolvedOn != null && organization.DissolvedOn.Value.IsSet)
                {
                    // Dissolution au plus tard : premier jour sans la structure.
                    DateTime latestDissolution = organization.DissolvedOn.Value.LatestExclusive.AddDays(-1);
                    if (period.ValidFrom.Earliest >= latestDissolution)
                    {
                        Problem(source, label, what + " : commence après la dissolution de la structure (" + organization.DissolvedOn.Value + ")");
                    }
                    else if (period.ValidUntil == null || (period.ValidUntil.Value.IsSet && period.ValidUntil.Value.Earliest > latestDissolution))
                    {
                        Problem(source, label, what + " : se prolonge après la dissolution de la structure (" + organization.DissolvedOn.Value + ")");
                    }
                }
            }

            // ---------- Chevauchements ----------

            public void Overlaps()
            {
                foreach (var player in _catalog.Players)
                {
                    if (player == null) continue;
                    CheckOverlaps(
                        _catalog.PackOf<Player>(player.Id),
                        "joueur " + player.Id,
                        "appartenances Active",
                        player.Memberships,
                        m => m.Status == MembershipStatus.Active,
                        m => string.Empty);
                }

                foreach (var staff in _catalog.Staff)
                {
                    if (staff == null) continue;
                    CheckOverlaps(
                        _catalog.PackOf<StaffMember>(staff.Id),
                        "staff " + staff.Id,
                        "postes du même type dans la même structure",
                        staff.Positions,
                        p => true,
                        p => p.Position + "|" + (p.OrganizationId ?? "nom:" + p.OrganizationName));
                }
            }

            private void CheckOverlaps<T>(string source, string label, string what, List<T> items, Func<T, bool> filter, Func<T, string> group)
                where T : DatedPeriod
            {
                for (int i = 0; i < items.Count; i++)
                {
                    var a = items[i];
                    if (a == null || !filter(a)) continue;
                    for (int j = i + 1; j < items.Count; j++)
                    {
                        var b = items[j];
                        if (b == null || !filter(b) || group(a) != group(b)) continue;
                        if (a.CertainlyOverlaps(b)) Problem(source, label, what + " qui se chevauchent (début " + a.ValidFrom + " et début " + b.ValidFrom + ")");
                        else if (a.PossiblyOverlaps(b)) Doubt(source, label, what + " qui se chevauchent peut-être, faute de dates précises (début " + a.ValidFrom + " et début " + b.ValidFrom + ")");
                    }
                }
            }

            // ---------- Paramètres du monde ----------

            public void WorldParamsYears()
            {
                var seen = new Dictionary<string, string>();
                foreach (var world in _catalog.WorldParams)
                {
                    if (world == null) continue;
                    string key = world.GameModuleId + "|" + world.Year;
                    if (seen.TryGetValue(key, out var first))
                    {
                        _catalog.Errors.Add("paramètres du monde " + world.Id + " : l'année " + world.Year + " du jeu " + world.GameModuleId + " est déjà documentée par " + first);
                    }
                    else seen[key] = world.Id;
                }
            }

            // ---------- Garde contre la fuite de noms réels ----------

            /// <summary>Entité d'un pack ou nom d'un pack de noms qui porte un terme gardé.</summary>
            private sealed class Owner
            {
                public string Pack;
                public string Detail;
            }

            /// <summary>
            /// Dès qu'un pack Real ou Names est chargé, aucun .json de Data/ (hors _cache/) n'a, dans un champ de nom (valeur
            /// décodée, forme NFC, sans la provenance), un nom d'entité d'un pack Real, un OrganizationName de ses fiches, ni
            /// un nom de circuit, de palier ou de sponsor d'un pack de noms, comme mot entier (limite testée du côté où le
            /// terme commence ou finit par une lettre ou un chiffre) et sans tenir compte de la casse. Errors cite le
            /// fichier et le pack, jamais l'entité ni le nom ; le détail est dans PackIssues.
            /// </summary>
            public void LeakGuard(string dataDirectory)
            {
                bool guarded = _catalog.Packs.Exists(p => p.Kind == PackKind.Real || p.Kind == PackKind.Names);
                if (!guarded) return;
                var terms = CollectTerms();
                if (terms.Count == 0 || !Directory.Exists(dataDirectory)) return;
                var keys = new List<string>(terms.Keys);
                keys.Sort((a, b) =>
                {
                    int c = string.Compare(a, b, StringComparison.OrdinalIgnoreCase);
                    return c != 0 ? c : string.CompareOrdinal(a, b);
                });
                foreach (var key in keys)
                {
                    terms[key].Sort((a, b) =>
                    {
                        int c = string.CompareOrdinal(a.Pack, b.Pack);
                        return c != 0 ? c : string.CompareOrdinal(a.Detail, b.Detail);
                    });
                }

                string root = Path.GetFullPath(dataDirectory).TrimEnd(Path.DirectorySeparatorChar);
                var files = new List<string>();
                Collect(root, Path.Combine(root, "_cache"), files);
                files.Sort(StringComparer.Ordinal);
                foreach (var file in files)
                {
                    string relative = "Data/" + file.Substring(root.Length + 1).Replace(Path.DirectorySeparatorChar, '/');
                    var values = new List<string>();
                    try
                    {
                        CollectNameValues(JsonDataLoader.ParseObject(File.ReadAllText(file), file), values);
                    }
                    catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is InvalidDataException)
                    {
                        _catalog.Errors.Add("fichier " + relative + " : illisible pour la garde des noms réels (" + e.GetType().Name + ")");
                        continue;
                    }

                    var packsReported = new HashSet<string>();
                    var detailsReported = new HashSet<string>();
                    foreach (var key in keys)
                    {
                        if (!values.Exists(v => ContainsWholeWord(v, key))) continue;
                        foreach (var owner in terms[key])
                        {
                            if (packsReported.Add(owner.Pack))
                            {
                                _catalog.Errors.Add("fichier " + relative + " : contient un nom d'une entité du pack " + owner.Pack + " (détail dans PackIssues)");
                            }

                            if (detailsReported.Add(owner.Pack + "|" + owner.Detail))
                            {
                                _catalog.PackIssues.Add("pack " + owner.Pack + " : garde des noms réels : " + relative + " contient un nom de " + owner.Detail);
                            }
                        }
                    }
                }
            }

            private Dictionary<string, List<Owner>> CollectTerms()
            {
                var terms = new Dictionary<string, List<Owner>>(StringComparer.OrdinalIgnoreCase);
                var entities = new List<KeyValuePair<IDataEntity, string>>();
                foreach (var organization in _catalog.Organizations) entities.Add(new KeyValuePair<IDataEntity, string>(organization, _catalog.PackOf<Organization>(organization?.Id)));
                foreach (var player in _catalog.Players) entities.Add(new KeyValuePair<IDataEntity, string>(player, _catalog.PackOf<Player>(player?.Id)));
                foreach (var staff in _catalog.Staff) entities.Add(new KeyValuePair<IDataEntity, string>(staff, _catalog.PackOf<StaffMember>(staff?.Id)));
                foreach (var tournament in _catalog.Tournaments) entities.Add(new KeyValuePair<IDataEntity, string>(tournament, _catalog.PackOf<Tournament>(tournament?.Id)));
                foreach (var discarded in _catalog.DiscardedPackEntities) entities.Add(new KeyValuePair<IDataEntity, string>(discarded.Entity, discarded.PackId));

                foreach (var pair in entities)
                {
                    string packId = pair.Value;
                    if (pair.Key == null || packId == null) continue;
                    var manifest = _catalog.Packs.Find(p => p.Id == packId);
                    if (manifest == null || manifest.Kind != PackKind.Real) continue;
                    if (pair.Key is Organization organization)
                    {
                        string owner = "la structure " + organization.Id;
                        AddTerm(terms, packId, owner, organization.DefaultName);
                        AddTerm(terms, packId, owner, organization.ShortName);
                        foreach (var alias in organization.Aliases) AddTerm(terms, packId, owner, alias);
                        foreach (var former in organization.FormerNames)
                        {
                            AddTerm(terms, packId, owner, former?.DefaultName);
                            AddTerm(terms, packId, owner, former?.ShortName);
                        }
                    }
                    else if (pair.Key is Player player)
                    {
                        string owner = "le joueur " + player.Id;
                        AddIdentityTerms(terms, packId, owner, player.Identity);
                        foreach (var membership in player.Memberships) AddTerm(terms, packId, owner, membership?.OrganizationName);
                    }
                    else if (pair.Key is StaffMember staff)
                    {
                        string owner = "le staff " + staff.Id;
                        AddIdentityTerms(terms, packId, owner, staff.Identity);
                        foreach (var position in staff.Positions) AddTerm(terms, packId, owner, position?.OrganizationName);
                    }
                    else if (pair.Key is Tournament tournament)
                    {
                        string owner = "le tournoi " + tournament.Id;
                        AddTerm(terms, packId, owner, tournament.DefaultName);
                        foreach (var participant in tournament.Participants) AddTerm(terms, packId, owner, participant?.OrganizationName);
                        foreach (var result in tournament.Results) AddTerm(terms, packId, owner, result?.OrganizationName);
                    }
                }

                // Noms de circuits, de paliers et de sponsors des packs de noms ; cartes, objets et module admis (ADR-031).
                foreach (var source in _catalog.NameSources)
                {
                    if (source.Kind != PackKind.Real && source.Kind != PackKind.Names) continue;
                    foreach (var entry in source.Pack.Names)
                    {
                        if (entry == null) continue;
                        if (entry.Target != NameTarget.Circuit && entry.Target != NameTarget.Tier && entry.Target != NameTarget.Sponsor) continue;
                        AddTerm(terms, source.PackId, "le nom " + entry.Target + " " + entry.Id + " du pack de noms " + source.Pack.Id, entry.Name);
                    }
                }

                return terms;
            }

            private static void AddIdentityTerms(Dictionary<string, List<Owner>> terms, string pack, string owner, PersonIdentity identity)
            {
                if (identity == null) return;
                AddTerm(terms, pack, owner, identity.Nickname);
                foreach (var alias in identity.Aliases) AddTerm(terms, pack, owner, alias);

                // Le prénom et le nom ne se gardent pas seuls (mots courants) : seulement ensemble.
                if (!string.IsNullOrWhiteSpace(identity.GivenName) && !string.IsNullOrWhiteSpace(identity.FamilyName))
                {
                    AddTerm(terms, pack, owner, identity.GivenName.Trim() + " " + identity.FamilyName.Trim());
                }
            }

            private static void AddTerm(Dictionary<string, List<Owner>> terms, string pack, string owner, string term)
            {
                if (term == null) return;
                term = Nfc(term.Trim());
                if (term.Length < MinTermLength) return;
                if (!terms.TryGetValue(term, out var owners))
                {
                    owners = new List<Owner>();
                    terms[term] = owners;
                }

                if (!owners.Exists(o => o.Pack == pack && o.Detail == owner)) owners.Add(new Owner { Pack = pack, Detail = owner });
            }

            private static string Nfc(string text)
            {
                try
                {
                    return text.Normalize(NormalizationForm.FormC);
                }
                catch (ArgumentException)
                {
                    return text;
                }
            }

            /// <summary>Valeurs de chaîne des champs de nom d'un fichier : jamais les clés, ni la provenance, ni les identifiants.</summary>
            private static void CollectNameValues(JToken token, List<string> values)
            {
                if (token is JObject obj)
                {
                    foreach (var property in obj.Properties())
                    {
                        if (string.Equals(property.Name, "provenance", StringComparison.OrdinalIgnoreCase)) continue;
                        if (NameKeys.Contains(property.Name) && IsStringOrStringList(property.Value)) AddValues(property.Value, values);
                        else CollectNameValues(property.Value, values);
                    }
                }
                else if (token is JArray array)
                {
                    foreach (var item in array) CollectNameValues(item, values);
                }
            }

            private static bool IsStringOrStringList(JToken token)
            {
                if (token.Type == JTokenType.String) return true;
                if (!(token is JArray array)) return false;
                foreach (var item in array)
                {
                    if (item.Type != JTokenType.String) return false;
                }

                return true;
            }

            private static void AddValues(JToken token, List<string> values)
            {
                if (token is JArray array)
                {
                    foreach (var item in array) values.Add(Nfc((string)item));
                }
                else values.Add(Nfc((string)token));
            }

            private static void Collect(string directory, string skip, List<string> files)
            {
                files.AddRange(Directory.GetFiles(directory, "*.json", SearchOption.TopDirectoryOnly));
                foreach (var sub in Directory.GetDirectories(directory))
                {
                    if (string.Equals(sub.TrimEnd(Path.DirectorySeparatorChar), skip, StringComparison.OrdinalIgnoreCase)) continue;
                    Collect(sub, skip, files);
                }
            }

            /// <summary>Mot entier : la limite ne se teste que du côté où le terme commence ou finit par une lettre ou un chiffre.</summary>
            private static bool ContainsWholeWord(string text, string term)
            {
                bool checkBefore = char.IsLetterOrDigit(term[0]);
                bool checkAfter = char.IsLetterOrDigit(term[term.Length - 1]);
                int index = 0;
                while (index <= text.Length - term.Length)
                {
                    index = text.IndexOf(term, index, StringComparison.OrdinalIgnoreCase);
                    if (index < 0) return false;
                    int end = index + term.Length;
                    bool before = !checkBefore || index == 0 || !char.IsLetterOrDigit(text[index - 1]);
                    bool after = !checkAfter || end >= text.Length || !char.IsLetterOrDigit(text[end]);
                    if (before && after) return true;
                    index++;
                }

                return false;
            }
        }
    }
}
