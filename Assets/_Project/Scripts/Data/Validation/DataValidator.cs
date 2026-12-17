using System;
using System.Collections.Generic;
using EM.Sim.Core.Common;
using EM.Sim.Core.Competition;
using EM.Sim.Core.Organizations;
using EM.Sim.Core.People;
using EM.Sim.Games.CounterStrike.Meta;

namespace EM.Data.Validation
{
    /// <summary>
    /// Contrôles entre fichiers sur un catalogue chargé (DATA_SCHEMA, section Validateurs) : références, dates
    /// impossibles, chevauchements, une année de WorldParams par jeu.
    /// Appelé à la fin de <see cref="GameDataCatalog.Load(string, IEnumerable{string})"/> (ADR-038). Un problème d'une
    /// entité du jeu de base va dans Errors (bloquant), un doute (dates imprécises) dans Warnings. Tout ce qui touche une
    /// entité de pack va dans PackIssues (non bloquant), doutes préfixés « doute : » : Errors et Warnings ne citent pas
    /// l'identifiant ni le nom d'une structure de pack, même écartée (visé par les tests pour les références, appartenances et postes ; aucune autre exception connue, mais pas de test par message). Une fiche de pack dont une référence (structure, joueur) est
    /// introuvable ou hors de portée est écartée, puis les références sont recontrôlées jusqu'au point fixe ; une date
    /// impossible ou un chevauchement la laisse chargée. Aucune horloge : le dernier instantané d'une structure vaut
    /// jusqu'à la fin des écosystèmes connus, borné par sa vie certaine. Le contrôle « rien de privé dans Data/ » d'une
    /// entité réelle est <see cref="PublicDataRules"/>, appelé à la lecture de chaque fichier de Data/ (ADR-039).
    /// </summary>
    public static class DataValidator
    {
        public static void Validate(GameDataCatalog catalog)
        {
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));
            var run = new Run(catalog);
            run.References();
            run.OrganizationSnapshots();
            run.ImpossibleDates();
            run.Overlaps();
            run.WorldParamsYears();
            run.RatingModelPeriods();
            run.DataStateRules();
            run.ResultsAfterDissolution();
            run.ImportMapRules();
            run.EcosystemDesignNames();
        }

        /// <summary>
        /// Problèmes de circuit et d'écosystème des instantanés d'une structure (la région doit exister dans un écosystème :
        /// ce contrôle-là appartient à l'appelant). Messages sans libellé de structure. Sert au passage des validateurs et à
        /// la fusion des compléments de pack, qui l'applique à sa cible avant de la garder (ADR-040).
        /// </summary>
        internal static List<string> SnapshotProblems(GameDataCatalog catalog, Organization organization)
        {
            var problems = new List<string>();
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
                foreach (var ecosystem in catalog.Ecosystems)
                {
                    if (!ecosystem.RegionIds.Contains(organization.RegionId)) continue;
                    if (ecosystem.ValidFrom >= to || (ecosystem.ValidUntil != null && ecosystem.ValidUntil.Value <= from)) continue;
                    covering++;
                    if (!ecosystem.Circuits.Exists(c => c != null && c.Id == snapshot.CircuitId))
                    {
                        problems.Add("instantané " + Snapshots.Label(snapshot.AsOf) + " : circuit " + snapshot.CircuitId + " absent de l'écosystème " + ecosystem.Id + ", en vigueur pendant cet instantané");
                    }
                }

                if (covering == 0)
                {
                    problems.Add("instantané " + Snapshots.Label(snapshot.AsOf) + " : aucun écosystème de la région " + organization.RegionId + " en vigueur pendant cet instantané");
                }
            }

            return problems;
        }

        private sealed class Run
        {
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

                    // Un instantané fusionné depuis un complément de pack (ADR-040) est un bloc privé : jamais dans Errors.
                    // La région vient de Data/ : son défaut reste une erreur de Data/, complément ou non.
                    string baseSource = _catalog.PackOf<Organization>(organization.Id);
                    string source = baseSource ?? _catalog.ComplementSourceOf<Organization>(organization.Id);
                    string label = "organisation " + organization.Id;
                    if (!AnyEcosystemHasRegion(organization.RegionId))
                    {
                        Problem(baseSource, label, "région " + organization.RegionId + " absente des écosystèmes");
                        continue;
                    }

                    foreach (var message in SnapshotProblems(_catalog, organization)) Problem(source, label, message);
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

            // ---------- Noms des écosystèmes ----------

            /// <summary>
            /// Un nom Design d'un écosystème du jeu de base porte au moins une source non blanche (la marque qu'il cite, ou le
            /// document qui fonde le regroupement) et des notes qui disent ce qu'il regroupe (ADR-041). Hors de
            /// EcosystemDefinition.Validate(), qui reste compatible avec la migration d'un fichier v0.
            /// </summary>
            public void EcosystemDesignNames()
            {
                foreach (var ecosystem in _catalog.Ecosystems)
                {
                    if (ecosystem == null) continue;
                    foreach (var tier in ecosystem.Tiers) DesignName(ecosystem.Id, "palier " + tier?.Id, tier?.NameProvenance);
                    foreach (var circuit in ecosystem.Circuits) DesignName(ecosystem.Id, "circuit " + circuit?.Id, circuit?.NameProvenance);
                }
            }

            private void DesignName(string ecosystemId, string label, Provenance provenance)
            {
                if (provenance == null || provenance.Status != ProvenanceStatus.Design) return;
                bool hasSource = provenance.Sources != null && provenance.Sources.Exists(s => !string.IsNullOrWhiteSpace(s));
                if (!hasSource) _catalog.Errors.Add("écosystème " + ecosystemId + " : " + label + " : nom : libellé Design sans source");
                if (string.IsNullOrWhiteSpace(provenance.Notes)) _catalog.Errors.Add("écosystème " + ecosystemId + " : " + label + " : nom : libellé Design sans notes");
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

            // ---------- Modèles de niveau ----------

            /// <summary>
            /// Un seul modèle de niveau par jeu et par date de début (null = depuis toujours) : sinon, lequel vaut ? Et un
            /// modèle de niveau est un choix de conception : provenance Design, jamais un fait sourcé ni une estimation.
            /// </summary>
            public void RatingModelPeriods()
            {
                var seen = new Dictionary<string, string>();
                foreach (var model in _catalog.RatingModels)
                {
                    if (model == null) continue;
                    if (model.Provenance != null && model.Provenance.Status != ProvenanceStatus.Design)
                    {
                        _catalog.Errors.Add("modèle de niveau " + model.Id + " : provenance Design attendue (des choix de conception, ADR-042)");
                    }

                    string from = model.ValidFrom == null ? "depuis toujours" : DatedPeriods.Day(model.ValidFrom.Value);
                    string key = model.GameModuleId + "|" + from;
                    if (seen.TryGetValue(key, out var first))
                    {
                        _catalog.Errors.Add("modèle de niveau " + model.Id + " : le jeu " + model.GameModuleId + " a déjà un modèle en vigueur à la même date (" + first + ")");
                    }
                    else seen[key] = model.Id;
                }
            }

            // ---------- Date d'état de Data/ (ADR-043) ----------

            /// <summary>
            /// Au plus une date d'état par jeu ; provenance Sourced si elle est écrite, Design si elle est null ; une entité
            /// réelle de Data/ exige une date écrite pour son jeu ; un tournoi réel de Data/ qui a des résultats ne finit pas
            /// le jour de cette date ni après (l'import a pu lire une page avant la finale). Les entités de pack ne sont pas concernées (leur date est celle du pack). Erreurs de Errors, sans
            /// valeur privée.
            /// </summary>
            public void DataStateRules()
            {
                var seen = new Dictionary<string, string>();
                foreach (var state in _catalog.DataStates)
                {
                    if (state == null) continue;
                    string game = state.GameModuleId ?? string.Empty;
                    if (seen.TryGetValue(game, out var first))
                    {
                        _catalog.Errors.Add("date d'état " + state.Id + " : le jeu " + game + " a déjà une date d'état (" + first + ")");
                    }
                    else seen[game] = state.Id;

                    if (state.Provenance == null) continue;
                    if (state.StateDate != null && state.Provenance.Status != ProvenanceStatus.Sourced)
                    {
                        _catalog.Errors.Add("date d'état " + state.Id + " : provenance Sourced attendue pour une date écrite (la date vient de l'import, ADR-043)");
                    }
                    else if (state.StateDate != null && !SourceMentions(state.Provenance, state.StateDate.Value))
                    {
                        _catalog.Errors.Add("date d'état " + state.Id + " : aucune source ne porte la date " + DatedPeriods.Day(state.StateDate.Value) + " (forme « consulté le AAAA-MM-JJ », ADR-043)");
                    }
                    else if (state.StateDate == null && state.Provenance.Status != ProvenanceStatus.Design)
                    {
                        _catalog.Errors.Add("date d'état " + state.Id + " : provenance Design attendue sans date (aucun état réel importé, ADR-043)");
                    }
                }

                var missing = new SortedDictionary<string, List<string>>(StringComparer.Ordinal);
                foreach (var organization in _catalog.Organizations) NoteWithoutState(organization, "structure", organization?.Origin, organization?.GameModuleId, missing);
                foreach (var player in _catalog.Players) NoteWithoutState(player, "joueur", player?.Origin, player?.GameModuleId, missing);
                foreach (var staff in _catalog.Staff) NoteWithoutState(staff, "staff", staff?.Origin, staff?.GameModuleId, missing);
                foreach (var tournament in _catalog.Tournaments) NoteWithoutState(tournament, "tournoi", tournament?.Origin, tournament?.GameModuleId, missing);
                foreach (var pair in missing)
                {
                    _catalog.Errors.Add("jeu " + pair.Key + " : " + pair.Value.Count + " entité(s) réelle(s) de Data/ sans date d'état écrite (premier : " + pair.Value[0] + ") : on ne sait pas de quel moment elles parlent (ADR-043)");
                }

                foreach (var tournament in _catalog.Tournaments)
                {
                    if (tournament == null || tournament.Origin != EntityOrigin.Real || tournament.Results.Count == 0) continue;
                    if (_catalog.PackOf<Tournament>(tournament.Id) != null) continue;
                    var stateDate = _catalog.StateDateOf(tournament.GameModuleId);
                    if (stateDate != null && tournament.EndDate >= stateDate.Value)
                    {
                        _catalog.Errors.Add("tournoi " + tournament.Id + " : des résultats pour un tournoi qui finit le " + DatedPeriods.Day(tournament.EndDate) + ", le jour de la date d'état de Data/ (" + DatedPeriods.Day(stateDate.Value) + ") ou après");
                    }
                }
            }

            /// <summary>
            /// Un résultat d'une structure classée dans un tournoi du jeu de base qui commence au plus tôt le premier jour sans elle
            /// est une erreur pour un tournoi réel (structure dissoute avant le tournoi, QA 20) ; les tournois fictifs ne sont pas contrôlés. Seules les impossibilités certaines comptent : une
            /// dissolution partielle (« 2026 ») se lit à sa fin la plus tardive. Un résultat par nom, une structure de pack ou un
            /// tournoi de pack ne sont pas contrôlés.
            /// </summary>
            public void ResultsAfterDissolution()
            {
                foreach (var tournament in _catalog.Tournaments)
                {
                    if (tournament == null || tournament.Origin != EntityOrigin.Real || _catalog.PackOf<Tournament>(tournament.Id) != null) continue;
                    foreach (var result in tournament.Results)
                    {
                        if (result == null || string.IsNullOrWhiteSpace(result.OrganizationId)) continue;
                        if (IsPackOrganization(result.OrganizationId)) continue;
                        if (!_organizations.TryGetValue(result.OrganizationId, out var organization)) continue;
                        if (organization.DissolvedOn == null || !organization.DissolvedOn.Value.IsSet) continue;
                        DateTime firstDayWithout = organization.DissolvedOn.Value.LatestExclusive.AddDays(-1);
                        if (tournament.StartDate >= firstDayWithout)
                        {
                            _catalog.Errors.Add("tournoi " + tournament.Id + " : un résultat pour " + result.OrganizationId + ", dissoute (" + organization.DissolvedOn.Value + ") avant le début du tournoi (" + DatedPeriods.Day(tournament.StartDate) + ")");
                        }
                    }
                }
            }

            // ---------- Tables d'import (ADR-046) ----------

            /// <summary>
            /// Provenance Design (le rangement est un choix de jeu), au plus une table par jeu et par source, chaque circuit
            /// et chaque région visés existent dans au moins un écosystème du jeu. Erreurs de Errors.
            /// </summary>
            public void ImportMapRules()
            {
                var seen = new Dictionary<string, string>(StringComparer.Ordinal);
                foreach (var map in _catalog.ImportMaps)
                {
                    if (map == null) continue;
                    string key = (map.GameModuleId ?? string.Empty) + "|" + (map.Source ?? string.Empty);
                    if (seen.TryGetValue(key, out var first))
                    {
                        _catalog.Errors.Add("table d'import " + map.Id + " : le jeu " + map.GameModuleId + " a déjà une table pour la source " + map.Source + " (" + first + ")");
                    }
                    else seen[key] = map.Id;

                    if (map.Provenance != null && map.Provenance.Status != ProvenanceStatus.Design)
                    {
                        _catalog.Errors.Add("table d'import " + map.Id + " : provenance Design attendue (le rangement est un choix de jeu, ADR-046)");
                    }

                    var circuits = new HashSet<string>(StringComparer.Ordinal);
                    var regions = new HashSet<string>(StringComparer.Ordinal);
                    foreach (var ecosystem in _catalog.Ecosystems)
                    {
                        if (ecosystem == null || !string.Equals(ecosystem.GameModuleId, map.GameModuleId, StringComparison.Ordinal)) continue;
                        foreach (var circuit in ecosystem.Circuits ?? new List<CircuitDefinition>()) if (circuit != null) circuits.Add(circuit.Id);
                        foreach (var region in ecosystem.RegionIds ?? new List<string>()) regions.Add(region);
                    }

                    foreach (var tier in map.Tiers ?? new List<ImportTier>())
                    {
                        if (tier == null) continue;
                        if (!string.IsNullOrEmpty(tier.CircuitId) && !circuits.Contains(tier.CircuitId))
                        {
                            _catalog.Errors.Add("table d'import " + map.Id + " : le circuit " + tier.CircuitId + " n'existe dans aucun écosystème du jeu " + map.GameModuleId);
                        }

                        if (!string.IsNullOrEmpty(tier.RegionId) && !regions.Contains(tier.RegionId))
                        {
                            _catalog.Errors.Add("table d'import " + map.Id + " : la région " + tier.RegionId + " n'existe dans aucun écosystème du jeu " + map.GameModuleId);
                        }
                    }

                    foreach (var region in map.Regions ?? new List<ImportRegion>())
                    {
                        if (region == null || string.IsNullOrEmpty(region.RegionId)) continue;
                        if (!regions.Contains(region.RegionId))
                        {
                            _catalog.Errors.Add("table d'import " + map.Id + " : la région " + region.RegionId + " n'existe dans aucun écosystème du jeu " + map.GameModuleId);
                        }
                    }
                }
            }

            private static bool SourceMentions(Provenance provenance, DateTime day)
            {
                string text = DatedPeriods.Day(day);
                foreach (var source in provenance.Sources)
                {
                    if (source != null && source.Contains(text)) return true;
                }

                return false;
            }

            private void NoteWithoutState(IDataEntity entity, string label, EntityOrigin? origin, string game, SortedDictionary<string, List<string>> missing)
            {
                if (entity == null || origin != EntityOrigin.Real) return;
                bool inBase = entity is Organization ? _catalog.PackOf<Organization>(entity.Id) == null
                    : entity is Player ? _catalog.PackOf<Player>(entity.Id) == null
                    : entity is StaffMember ? _catalog.PackOf<StaffMember>(entity.Id) == null
                    : _catalog.PackOf<Tournament>(entity.Id) == null;
                if (!inBase || _catalog.StateDateOf(game) != null) return;
                string key = game ?? string.Empty;
                if (!missing.TryGetValue(key, out var list)) missing[key] = list = new List<string>();
                list.Add(label + " " + entity.Id);
            }
        }
    }

    /// <summary>
    /// Contrôle « rien de privé dans Data/ » (ADR-039) : Data/ est public, une entité réelle n'y porte que son identité
    /// publique, ses équipes et ses résultats sourcés. Liste blanche par type d'entité ; à l'intérieur d'un type, liste
    /// noire de champs, figée par le test de classification par réflexion (ADR-039, complément du 2026-12-09). Profil d'une
    /// personne : les rôles seuls. Personnalité, tempérament, défauts, attributs de jeu, détails (occupation, langues), contrats,
    /// finances, ADN, climat, notes et doutes sur une personne en sont exclus,
    /// quel que soit leur statut ; tout bloc admis a une provenance effective Sourced avec au moins une source. Les
    /// messages ne citent jamais le nom d'une personne : le chargeur y ajoute l'identifiant de l'entité. Un type
    /// d'entité que cette liste ne connaît pas est refusé tant qu'on ne l'y a pas ajouté.
    /// </summary>
    public static class PublicDataRules
    {
        /// <summary>
        /// Message du refus du bloc de détails (ADR-040) : occupation (études, emploi hors esport : vie privée) et langues
        /// (souvent déduites, jamais affirmées par une source publique). Un complément de pack les apporte.
        /// </summary>
        public const string DetailsRefused = "détails (occupation, langues) interdits dans Data/ (complément de pack de UserData/)";

        /// <summary>Erreurs d'une entité réelle de Data/ ; vide pour une entité qui n'est pas réelle.</summary>
        public static List<string> Check(IOriginEntity entity)
        {
            var errors = new List<string>();
            if (entity == null || entity.Origin != EntityOrigin.Real) return errors;
            switch (entity)
            {
                case Player player:
                    CheckPerson(player.Provenance, errors);
                    Block(player.Identity?.Provenance, "identité", true, errors);
                    Block(player.Birth?.Provenance, "naissance", true, errors);
                    Block(player.Profile?.Provenance, "profil", true, errors);
                    if (player.Details != null) errors.Add(DetailsRefused);
                    if (player.Ratings.Count > 0) errors.Add("attributs de jeu interdits dans Data/ (estimations : pack de UserData/)");
                    if (player.Personality != null) errors.Add("personnalité interdite dans Data/ (pack de UserData/)");
                    if (player.Temperament != null) errors.Add("tempérament interdit dans Data/ (pack de UserData/)");
                    if (player.Flaws.Count > 0) errors.Add("défauts interdits dans Data/");
                    foreach (var membership in player.Memberships)
                    {
                        if (membership == null) continue;
                        Block(membership.Provenance, "appartenance", true, errors);
                        if (membership.Contract != null) errors.Add("appartenance : contrat interdit dans Data/ (pack de UserData/)");
                    }

                    break;
                case StaffMember staff:
                    CheckPerson(staff.Provenance, errors);
                    Block(staff.Identity?.Provenance, "identité", true, errors);
                    Block(staff.Birth?.Provenance, "naissance", true, errors);
                    if (staff.Details != null) errors.Add(DetailsRefused);
                    if (staff.Ratings.Count > 0) errors.Add("attributs de jeu interdits dans Data/ (estimations : pack de UserData/)");
                    if (staff.Personality != null) errors.Add("personnalité interdite dans Data/ (pack de UserData/)");
                    foreach (var position in staff.Positions)
                    {
                        if (position == null) continue;
                        Block(position.Provenance, "poste", true, errors);
                        if (position.Contract != null) errors.Add("poste : contrat interdit dans Data/ (pack de UserData/)");
                    }

                    break;
                case Organization organization:
                    Block(organization.Provenance, "fichier", false, errors);
                    if (organization.Snapshots.Count > 0) errors.Add("instantanés interdits dans Data/ : finances, ADN, climat et attentes d'une structure réelle sont estimés (pack de UserData/)");
                    break;
                case Tournament tournament:
                    Block(tournament.Provenance, "fichier", false, errors);
                    break;
                default:
                    errors.Add("type d'entité réelle absent de la liste blanche de Data/ : " + entity.GetType().Name);
                    break;
            }

            return errors;
        }

        /// <summary>
        /// Fil de détente : une entité Fictional de Data/ n'a ni page Liquipedia ni identifiant externe ; s'il en porte un,
        /// c'est sans doute une personne ou une structure réelle déclarée fictive pour échapper au contrôle.
        /// </summary>
        public static List<string> CheckFictional(IOriginEntity entity)
        {
            var errors = new List<string>();
            if (entity == null || entity.Origin != EntityOrigin.Fictional) return errors;
            ExternalIds ids = null;
            switch (entity)
            {
                case Player player: ids = player.ExternalIds; break;
                case StaffMember staff: ids = staff.ExternalIds; break;
                case Organization organization: ids = organization.ExternalIds; break;
                case Tournament tournament: ids = tournament.ExternalIds; break;
            }

            if (ids != null && !ids.IsEmpty) errors.Add("entité Fictional avec un identifiant externe (page Liquipedia) : une fiche fictive n'en a pas, une entité réelle s'écrit Real");
            return errors;
        }

        /// <summary>Fichier d'une personne : provenance Sourced avec source, ni doute ni note.</summary>
        private static void CheckPerson(Provenance file, List<string> errors) => Block(file, "fichier", true, errors);

        /// <summary>
        /// Provenance propre d'un bloc (ou du fichier) : Sourced avec une source ; pour une personne, ni doute ni note. Un
        /// bloc sans provenance propre hérite de celle du fichier, déjà contrôlée.
        /// </summary>
        private static void Block(Provenance provenance, string block, bool person, List<string> errors)
        {
            if (provenance == null)
            {
                if (block == "fichier") errors.Add("fichier : provenance manquante, Data/ n'admet que des données Sourced avec au moins une source");
                return;
            }

            if (provenance.Status != ProvenanceStatus.Sourced)
            {
                errors.Add(block + " : Data/ n'admet que des données Sourced (provenance effective ; une source est exigée par le contrôle générique de la provenance)");
                return;
            }

            if (person && provenance.Uncertain) errors.Add(block + " : doute (uncertain) interdit sur une personne réelle dans Data/ (pack de UserData/)");
            if (person && !string.IsNullOrWhiteSpace(provenance.Notes)) errors.Add(block + " : note interdite sur une personne réelle dans Data/ (pack de UserData/)");
        }
    }
}
