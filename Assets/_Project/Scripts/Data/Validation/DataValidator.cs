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
    /// entité de pack va dans PackIssues (non bloquant), doutes préfixés « doute : » : Errors et Warnings ne citent pas
    /// l'identifiant ni le nom d'une structure de pack, même écartée (visé par les tests pour les références, appartenances et postes ; aucune autre exception connue, mais pas de test par message). Une fiche de pack dont une référence (structure, joueur) est
    /// introuvable ou hors de portée est écartée, puis les références sont recontrôlées jusqu'au point fixe ; une date
    /// impossible ou un chevauchement la laisse chargée. Aucune horloge : le dernier instantané d'une structure vaut
    /// jusqu'à la fin des écosystèmes connus, borné par sa vie certaine. Les constats de la garde des noms réels vont dans
    /// LeakGuardIssues, liste séparée de Errors : non bloquante pour jouer, bloquante dans Tools/validators (ADR-038,
    /// complément du 2026-12-08).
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
            /// <summary>Longueur minimale d'un terme cherché comme mot entier : en dessous, trop de mots courants ; il se garde alors en égalité exacte de la valeur entière d'un champ nickname, aliases, shortName, defaultName ou organizationName.</summary>
            private const int MinTermLength = 4;

            /// <summary>Longueur maximale du préfixe d'un identifiant de carte (« de_ », « cs_ ») retiré pour obtenir son nom affiché.</summary>
            private const int MaxMapPrefixLength = 3;

            /// <summary>Champs de nom des fichiers de Data/ (clés JSON) que la garde compare ; rien d'autre n'est lu (ni label : un libellé de règles cite des cartes et des armes admises).</summary>
            private static readonly HashSet<string> NameKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "defaultName", "shortName", "aliases", "nickname", "givenName", "familyName", "organizationName",
            };

            /// <summary>Champs où un terme court (moins de MinTermLength caractères) se compare à la valeur entière.</summary>
            private static readonly HashSet<string> ExactKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "nickname", "aliases", "shortName", "defaultName", "organizationName",
            };

            /// <summary>Champs de nom lus en souple dans un fichier de pack refusé (hors aliases, listes, et name des entrées de noms).</summary>
            private static readonly HashSet<string> SoftKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "defaultName", "shortName", "nickname", "organizationName",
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

                // Fiches de pack déjà écartées à la lecture (Validate en échec, id en double) : une référence vers elles
                // se traite comme une fiche écartée par cette passe, jamais comme « introuvable » (qui citerait l'id).
                // Un doublon de pack d'un id resté chargé (jeu de base ou autre pack) n'y entre pas : la fiche chargée
                // garde ses contrôles et son libellé.
                foreach (var discarded in catalog.DiscardedPackEntities)
                {
                    string id = discarded.Entity?.Id;
                    if (id == null) continue;
                    if (discarded.Entity is Organization && !_organizations.ContainsKey(id)) _gone["o|" + id] = discarded.PackId;
                    else if (discarded.Entity is Player && !_players.ContainsKey(id)) _gone["p|" + id] = discarded.PackId;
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
                        string what = "appartenance à " + OrganizationLabel(source, membership.OrganizationId, membership.OrganizationName) + " (" + membership.ValidFrom + ")";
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
                        string what = "poste " + position.Position + " à " + OrganizationLabel(source, position.OrganizationId, position.OrganizationName) + " (" + position.ValidFrom + ")";
                        CheckLife(source, "staff " + staff.Id, what, position, staff.Birth, position.OrganizationId);
                    }
                }
            }

            /// <summary>La structure est celle d'un pack, chargée ou écartée (à la lecture, ou par cette passe).</summary>
            private bool IsPackOrganization(string id) =>
                id != null && (_catalog.PackOf<Organization>(id) != null
                               || (!_organizations.ContainsKey(id) && _gone.ContainsKey("o|" + id)));

            /// <summary>Structure citée dans un message d'Errors : une entité de base ne cite pas l'id d'une structure de pack, même écartée.</summary>
            private string OrganizationLabel(string source, string id, string name)
            {
                if (source == null && IsPackOrganization(id)) return "une structure d'un pack";
                return id ?? name ?? "?";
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

                // Une entité de base qui vise une organisation de pack : la référence est déjà une erreur (détail dans
                // PackIssues) ; ses dates ne se contrôlent pas ici, Errors ne citerait que l'id et les dates du pack.
                if (source == null && IsPackOrganization(organizationId)) return;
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

                /// <summary>Identifiant de l'entrée d'un pack de noms ; null pour une entité.</summary>
                public string EntryId;
            }

            /// <summary>
            /// Termes gardés. Words : termes d'au moins MinTermLength caractères, cherchés comme mots entiers dans les
            /// champs de nom. Exact : termes plus courts (pseudos de 2 ou 3 lettres, abréviations), comparés à la valeur
            /// entière d'un champ nickname, aliases, shortName, defaultName ou organizationName seulement.
            /// </summary>
            private sealed class Terms
            {
                public readonly Dictionary<string, List<Owner>> Words = new Dictionary<string, List<Owner>>(StringComparer.OrdinalIgnoreCase);
                public readonly Dictionary<string, List<Owner>> Exact = new Dictionary<string, List<Owner>>(StringComparer.OrdinalIgnoreCase);
            }

            /// <summary>
            /// Dès qu'un pack Real ou Names est chargé, aucun .json de Data/ (hors _cache/) n'a, dans un champ de nom (valeur
            /// décodée, forme NFC, sans la provenance), un nom d'entité d'un pack Real (ni son OrganizationName), ni un nom
            /// de circuit, de palier ou de sponsor d'un pack de noms (entrée sans cible comprise, d'après son id dans le jeu
            /// de base), comme mot entier (limite testée du côté où le terme commence ou finit par une lettre ou un
            /// chiffre) et sans tenir compte de la casse. Un nom complet se compare aussi en « givenName familyName ». Un
            /// terme de moins de MinTermLength caractères (de toute source) ne se garde qu'en égalité avec la valeur entière d'un champ
            /// nickname, aliases, shortName, defaultName ou organizationName. Un terme égal au nom affiché d'une carte, d'un objet ou d'un module n'est jamais gardé (ADR-031) ; label n'est pas comparé. Une entrée de noms égale à un nom de Data/ est signalée à part. Un fichier de pack Real ou Names refusé à la lecture est compté par pack (nom relu en souple si le JSON se lit). Les constats vont dans LeakGuardIssues (non bloquant pour jouer, bloquant
            /// dans Tools/validators) : ils citent le fichier et le pack, jamais l'entité ni le nom ; le détail est dans
            /// PackIssues.
            /// </summary>
            public void LeakGuard(string dataDirectory)
            {
                bool guarded = _catalog.Packs.Exists(p => p.Kind == PackKind.Real || p.Kind == PackKind.Names);
                if (!guarded) return;

                // Fichiers d'un pack Real ou Names refusés à la lecture : comptés par pack, sans nom (erreur de garde).
                foreach (var pair in _catalog.UnreadPackFileCounts)
                {
                    _catalog.LeakGuardIssues.Add("pack " + pair.Key + " : " + pair.Value + " fichier(s) illisible(s) ou écarté(s) à la lecture (détail dans PackIssues) : leurs noms ne sont gardés que si leur JSON se relit en souple");
                }

                var terms = CollectTerms();
                if ((terms.Words.Count == 0 && terms.Exact.Count == 0) || !Directory.Exists(dataDirectory)) return;
                var wordKeys = SortedKeys(terms.Words);
                var exactKeys = SortedKeys(terms.Exact);

                var redundant = new HashSet<string>();
                string root = Path.GetFullPath(dataDirectory).TrimEnd(Path.DirectorySeparatorChar);
                var files = new List<string>();
                Collect(root, Path.Combine(root, "_cache"), files);
                files.Sort(StringComparer.Ordinal);
                foreach (var file in files)
                {
                    string relative = "Data/" + file.Substring(root.Length + 1).Replace(Path.DirectorySeparatorChar, '/');
                    var values = new List<string>();
                    var exactValues = new List<string>();
                    try
                    {
                        CollectNameValues(JsonDataLoader.ParseObject(File.ReadAllText(file), file), values, exactValues);
                    }
                    catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is InvalidDataException)
                    {
                        _catalog.LeakGuardIssues.Add("fichier " + relative + " : illisible pour la garde des noms réels (" + e.GetType().Name + ")");
                        continue;
                    }

                    var packsReported = new HashSet<string>();
                    var detailsReported = new HashSet<string>();
                    foreach (var key in wordKeys)
                    {
                        if (!values.Exists(v => ContainsWholeWord(v, key))) continue;
                        Report(relative, terms.Words[key], values.Exists(v => string.Equals(v, key, StringComparison.OrdinalIgnoreCase)), packsReported, detailsReported, redundant);
                    }

                    foreach (var key in exactKeys)
                    {
                        if (exactValues.Exists(v => string.Equals(v, key, StringComparison.OrdinalIgnoreCase))) Report(relative, terms.Exact[key], true, packsReported, detailsReported, redundant);
                    }
                }
            }

            /// <param name="equalsAValue">Le terme est la valeur entière d'un champ de nom du fichier : une entrée d'un pack de noms qui égale un nom de Data/ y est aussi signalée à part (redondante, ou fuite d'un vrai nom : à trancher en lisant Data/).</param>
            private void Report(string relative, List<Owner> owners, bool equalsAValue, HashSet<string> packsReported, HashSet<string> detailsReported, HashSet<string> redundant)
            {
                foreach (var owner in owners)
                {
                    if (equalsAValue && owner.EntryId != null && redundant.Add(owner.Pack + "|" + owner.EntryId))
                    {
                        _catalog.LeakGuardIssues.Add("pack " + owner.Pack + " : entrée " + owner.EntryId + " : nom identique à un nom du jeu de base, à retirer du pack local");
                    }

                    if (packsReported.Add(owner.Pack))
                    {
                        _catalog.LeakGuardIssues.Add("fichier " + relative + " : contient un nom d'une entité du pack " + owner.Pack + " (détail dans PackIssues)");
                    }

                    if (detailsReported.Add(owner.Pack + "|" + owner.Detail))
                    {
                        _catalog.PackIssues.Add("pack " + owner.Pack + " : garde des noms réels : " + relative + " contient un nom de " + owner.Detail);
                    }
                }
            }

            /// <summary>Clés triées (casse ignorée, puis ordinal) et propriétaires triés : sortie stable.</summary>
            private static List<string> SortedKeys(Dictionary<string, List<Owner>> terms)
            {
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

                return keys;
            }

            private Terms CollectTerms()
            {
                var terms = new Terms();
                var index = new BaseIdIndex(_catalog);
                var entities = new List<KeyValuePair<IDataEntity, string>>();
                foreach (var organization in _catalog.Organizations) entities.Add(new KeyValuePair<IDataEntity, string>(organization, _catalog.PackOf<Organization>(organization?.Id)));
                foreach (var player in _catalog.Players) entities.Add(new KeyValuePair<IDataEntity, string>(player, _catalog.PackOf<Player>(player?.Id)));
                foreach (var staff in _catalog.Staff) entities.Add(new KeyValuePair<IDataEntity, string>(staff, _catalog.PackOf<StaffMember>(staff?.Id)));
                foreach (var tournament in _catalog.Tournaments) entities.Add(new KeyValuePair<IDataEntity, string>(tournament, _catalog.PackOf<Tournament>(tournament?.Id)));

                // Fiches écartées, dès la lecture ou par cette passe : leurs noms restent gardés.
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

                // Noms des packs de noms : circuits, paliers et sponsors gardés ; cartes, objets et module admis (ADR-031).
                // Aucune exclusion « égal au nom de base » : une entrée égale à un nom de Data/ est signalée par la garde.
                foreach (var source in _catalog.NameSources)
                {
                    if (source.Kind != PackKind.Real && source.Kind != PackKind.Names) continue;
                    foreach (var entry in source.Pack.Names)
                    {
                        if (entry == null) continue;
                        NameTarget target;
                        if (entry.Target != null) target = entry.Target.Value;
                        else if (!index.TryResolve(entry.Id, out target)) continue;
                        if (target != NameTarget.Circuit && target != NameTarget.Tier && target != NameTarget.Sponsor) continue;
                        AddTerm(terms, source.PackId, "le nom " + target + " " + entry.Id + " du pack de noms " + source.Pack.Id, entry.Name, entry.Id);
                    }
                }

                // Fichiers d'un pack refusés par la lecture stricte : leurs champs de nom, relus en souple.
                foreach (var soft in _catalog.SoftPackFiles)
                {
                    var softPack = _catalog.Packs.Find(p => p.Id == soft.PackId);
                    if (softPack == null || (softPack.Kind != PackKind.Real && softPack.Kind != PackKind.Names)) continue;
                    AddSoftTerms(terms, soft.PackId, index, soft.Root);
                }

                // Noms affichés des cartes, objets et modules de jeu : admis (ADR-031), jamais gardés.
                foreach (var dictionary in new[] { terms.Words, terms.Exact })
                {
                    foreach (var key in new List<string>(dictionary.Keys))
                    {
                        if (index.AdmittedNames.Contains(AdmittedForm(key))) dictionary.Remove(key);
                    }
                }

                // Décompte par pack Real ou Names chargé (0 compris : un pack qui ne protège rien se voit).
                foreach (var manifest in _catalog.Packs)
                {
                    if (manifest.Kind != PackKind.Real && manifest.Kind != PackKind.Names) continue;
                    var distinct = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    foreach (var dictionary in new[] { terms.Words, terms.Exact })
                    {
                        foreach (var term in dictionary)
                        {
                            if (term.Value.Exists(o => o.Pack == manifest.Id)) distinct.Add(term.Key);
                        }
                    }

                    _catalog.GuardedNameCounts[manifest.Id] = distinct.Count;
                }

                return terms;
            }

            /// <summary>
            /// Ce que le jeu de base nomme : circuits et paliers (avec leurs noms neutres), sponsors, cartes, objets et
            /// modules de jeu. Sert à lire une entrée de pack de noms sans cible d'après son identifiant.
            /// </summary>
            private sealed class BaseIdIndex
            {
                private readonly HashSet<string> _ignored = new HashSet<string>();
                private readonly Dictionary<string, NameTarget> _kinds = new Dictionary<string, NameTarget>();

                /// <summary>Noms affichés des cartes, objets et modules de jeu du jeu de base (identifiant lu comme un nom, préfixe de carte retiré), admis par l'ADR-031.</summary>
                public HashSet<string> AdmittedNames { get; } = new HashSet<string>();

                public BaseIdIndex(GameDataCatalog catalog)
                {
                    foreach (var ecosystem in catalog.Ecosystems)
                    {
                        if (ecosystem == null) continue;
                        if (ecosystem.GameModuleId != null) _ignored.Add(ecosystem.GameModuleId);
                        foreach (var circuit in ecosystem.Circuits) Guard(circuit?.Id, NameTarget.Circuit);
                        foreach (var tier in ecosystem.Tiers) Guard(tier?.Id, NameTarget.Tier);
                    }

                    foreach (var organization in catalog.Organizations)
                    {
                        if (organization == null || catalog.PackOf<Organization>(organization.Id) != null) continue;
                        foreach (var snapshot in organization.Snapshots)
                        {
                            if (snapshot == null) continue;
                            foreach (var sponsor in snapshot.SponsorIds) Guard(sponsor, NameTarget.Sponsor);
                        }
                    }

                    foreach (var world in catalog.WorldParams)
                    {
                        if (world?.GameModuleId != null) _ignored.Add(world.GameModuleId);
                    }

                    foreach (var ruleset in catalog.Rulesets.All)
                    {
                        foreach (var map in ruleset.MapPool) _ignored.Add(map);
                        foreach (var kit in ruleset.BuyKits) foreach (var item in kit?.ItemIds ?? new List<string>()) _ignored.Add(item);
                        foreach (var item in ruleset.Items) _ignored.Add(item?.Id);
                    }

                    foreach (var id in _ignored)
                    {
                        if (id == null) continue;
                        AdmittedNames.Add(AdmittedForm(id));
                        int prefix = id.IndexOf('_');
                        if (prefix > 0 && prefix <= MaxMapPrefixLength && prefix < id.Length - 1) AdmittedNames.Add(AdmittedForm(id.Substring(prefix + 1)));
                    }
                }

                private void Guard(string id, NameTarget target)
                {
                    if (id == null) return;
                    if (!_kinds.ContainsKey(id)) _kinds[id] = target;
                }

                /// <summary>Nature d'une entrée sans cible : circuit, palier ou sponsor du jeu de base, sinon carte, objet ou module (false : ignorée), sinon inconnue (gardée, comme un circuit).</summary>
                public bool TryResolve(string id, out NameTarget target)
                {
                    if (id != null && _kinds.TryGetValue(id, out target)) return true;
                    target = NameTarget.Circuit;
                    return id == null || !_ignored.Contains(id);
                }
            }

            private static void AddIdentityTerms(Terms terms, string pack, string owner, PersonIdentity identity)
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

            /// <summary>Un terme de moins de MinTermLength caractères, de toute source, se garde en égalité exacte avec la valeur entière d'un champ.</summary>
            private static void AddTerm(Terms terms, string pack, string owner, string term, string entryId = null)
            {
                if (term == null) return;
                term = Nfc(term.Trim());
                if (term.Length == 0) return;
                Dictionary<string, List<Owner>> target = term.Length < MinTermLength ? terms.Exact : terms.Words;

                if (!target.TryGetValue(term, out var owners))
                {
                    owners = new List<Owner>();
                    target[term] = owners;
                }

                if (!owners.Exists(o => o.Pack == pack && o.Detail == owner)) owners.Add(new Owner { Pack = pack, Detail = owner, EntryId = entryId });
            }

            /// <summary>Forme comparée aux noms affichés des cartes, objets et modules : sans casse, « _ » et « - » lus comme des espaces.</summary>
            private static string AdmittedForm(string text) => Nfc(text.Trim()).ToLowerInvariant().Replace('_', ' ').Replace('-', ' ').Trim();

            /// <summary>
            /// Termes d'un fichier de pack refusé par la lecture stricte (JSON relu en souple) : pseudo, alias, abréviation,
            /// noms de structure, « givenName familyName », et « name » d'une entrée de noms (hors carte, objet, module).
            /// </summary>
            private static void AddSoftTerms(Terms terms, string pack, BaseIdIndex index, JToken token)
            {
                const string owner = "un fichier refusé à la lecture";
                if (token is JArray array)
                {
                    foreach (var item in array) AddSoftTerms(terms, pack, index, item);
                    return;
                }

                if (!(token is JObject obj)) return;
                var given = obj.GetValue("givenName", StringComparison.OrdinalIgnoreCase);
                var family = obj.GetValue("familyName", StringComparison.OrdinalIgnoreCase);
                if (given != null && family != null && given.Type == JTokenType.String && family.Type == JTokenType.String)
                {
                    AddTerm(terms, pack, owner, ((string)given).Trim() + " " + ((string)family).Trim());
                }

                foreach (var property in obj.Properties())
                {
                    if (string.Equals(property.Name, "provenance", StringComparison.OrdinalIgnoreCase)) continue;
                    if (property.Value.Type == JTokenType.String)
                    {
                        string text = (string)property.Value;
                        if (SoftKeys.Contains(property.Name)) AddTerm(terms, pack, owner, text);
                        else if (string.Equals(property.Name, "name", StringComparison.OrdinalIgnoreCase)) AddSoftEntry(terms, pack, index, obj, text);
                    }
                    else if (string.Equals(property.Name, "aliases", StringComparison.OrdinalIgnoreCase) && property.Value is JArray aliases)
                    {
                        foreach (var alias in aliases)
                        {
                            if (alias.Type == JTokenType.String) AddTerm(terms, pack, owner, (string)alias);
                        }
                    }
                    else AddSoftTerms(terms, pack, index, property.Value);
                }
            }

            private static void AddSoftEntry(Terms terms, string pack, BaseIdIndex index, JObject entry, string name)
            {
                string id = entry.GetValue("id", StringComparison.OrdinalIgnoreCase)?.Type == JTokenType.String ? (string)entry.GetValue("id", StringComparison.OrdinalIgnoreCase) : null;
                string kind = entry.GetValue("target", StringComparison.OrdinalIgnoreCase)?.Type == JTokenType.String ? (string)entry.GetValue("target", StringComparison.OrdinalIgnoreCase) : null;
                if (kind != null && (string.Equals(kind, nameof(NameTarget.Map), StringComparison.OrdinalIgnoreCase) || string.Equals(kind, nameof(NameTarget.Item), StringComparison.OrdinalIgnoreCase) || string.Equals(kind, nameof(NameTarget.GameModule), StringComparison.OrdinalIgnoreCase))) return;
                if (kind == null && id != null && !index.TryResolve(id, out _)) return;
                AddTerm(terms, pack, "une entrée de noms d'un fichier refusé à la lecture", name, id);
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

            /// <summary>
            /// Valeurs de chaîne des champs de nom d'un fichier : jamais les clés, ni la provenance, ni les identifiants.
            /// exact reçoit en plus celles des champs nickname, aliases, shortName, defaultName et organizationName (égalité des termes courts). Un objet
            /// qui porte givenName et familyName ajoute aussi « givenName familyName ».
            /// </summary>
            private static void CollectNameValues(JToken token, List<string> values, List<string> exact)
            {
                if (token is JObject obj)
                {
                    var given = obj.GetValue("givenName", StringComparison.OrdinalIgnoreCase);
                    var family = obj.GetValue("familyName", StringComparison.OrdinalIgnoreCase);
                    if (given != null && family != null && given.Type == JTokenType.String && family.Type == JTokenType.String)
                    {
                        string full = Nfc(((string)given).Trim() + " " + ((string)family).Trim());
                        values.Add(full);
                        exact.Add(full);
                    }

                    foreach (var property in obj.Properties())
                    {
                        if (string.Equals(property.Name, "provenance", StringComparison.OrdinalIgnoreCase)) continue;
                        if (NameKeys.Contains(property.Name) && IsStringOrStringList(property.Value))
                        {
                            AddValues(property.Value, values);
                            if (ExactKeys.Contains(property.Name)) AddValues(property.Value, exact);
                        }
                        else CollectNameValues(property.Value, values, exact);
                    }
                }
                else if (token is JArray array)
                {
                    foreach (var item in array) CollectNameValues(item, values, exact);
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
                    foreach (var item in array) values.Add(Nfc(((string)item).Trim()));
                }
                else values.Add(Nfc(((string)token).Trim()));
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
