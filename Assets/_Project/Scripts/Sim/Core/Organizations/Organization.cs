using System;
using System.Collections.Generic;
using EM.Sim.Core.Common;
using EM.Sim.Core.Teams;

namespace EM.Sim.Core.Organizations
{
    /// <summary>
    /// Structure (club) : identité, anciens noms datés, instantanés de son état au départ d'une partie (finances, ADN,
    /// climat, attentes, classement). Remplace ClubProfile (ADR-034). Les données décrivent le monde au départ ; ensuite,
    /// la sauvegarde seule fait foi. Les rosters ne s'écrivent pas ici : ils se déduisent des appartenances des joueurs et
    /// des postes du staff, seule source de vérité.
    /// </summary>
    public sealed class Organization : IOriginEntity
    {
        public int SchemaVersion { get; set; }
        public string Id { get; set; }
        public EntityOrigin Origin { get; set; }
        public string GameModuleId { get; set; }
        public ExternalIds ExternalIds { get; set; }

        /// <summary>Nom courant (à la date de référence) : le vrai nom d'une structure réelle sourcée de Data/ (ADR-039), le nom inventé d'une structure fictive.</summary>
        public string DefaultName { get; set; }

        /// <summary>Abréviation affichée dans les tableaux (facultative).</summary>
        public string ShortName { get; set; }

        /// <summary>Anciens noms de la même structure, datés : un renommage, pas un rachat de roster.</summary>
        public List<OrganizationName> FormerNames { get; set; } = new List<OrganizationName>();

        /// <summary>Autres noms connus, non datés (abréviations, noms de sponsor) : ils servent à l'ingestion.</summary>
        public List<string> Aliases { get; set; } = new List<string>();

        /// <summary>Région compétitive de l'écosystème (ex. « europe », « north-america »).</summary>
        public string RegionId { get; set; }

        /// <summary>Pays ISO 3166-1 alpha-2 (facultatif).</summary>
        public string CountryCode { get; set; }

        /// <summary>Fondation ; null = inconnue.</summary>
        public PartialDate? FoundedOn { get; set; }

        /// <summary>Premier jour sans la structure (exclu) ; null = toujours active, écrit explicitement.</summary>
        [MustBeWritten]
        public PartialDate? DissolvedOn { get; set; }

        /// <summary>Structure mère d'une académie (facultative).</summary>
        public string ParentOrganizationId { get; set; }

        /// <summary>
        /// États datés. Facultatifs pour une structure réelle : sans instantané, la simulation de la phase 5 déduit un état
        /// des paramètres du monde (WorldParams) ; le mode B l'exige d'ici là. Absents d'une structure personnalisée de pack,
        /// gabarit dont le palier, la trésorerie et les attentes se choisissent à la création de partie.
        /// </summary>
        public List<OrganizationSnapshot> Snapshots { get; set; } = new List<OrganizationSnapshot>();

        public Provenance Provenance { get; set; }

        public bool IsActiveAt(DateTime date) =>
            (FoundedOn == null || !FoundedOn.Value.IsSet || date >= FoundedOn.Value.Earliest) &&
            (DissolvedOn == null || !DissolvedOn.Value.IsSet || date < DissolvedOn.Value.Earliest);

        /// <summary>Nom à une date : l'ancien nom qui la couvre, sinon le nom courant.</summary>
        public string NameAt(DateTime date) => DatedPeriods.At(FormerNames, date)?.DefaultName ?? DefaultName;

        /// <summary>Instantané en vigueur à une date ; null si aucun ne la couvre.</summary>
        public OrganizationSnapshot SnapshotAt(DateTime date) => Common.Snapshots.At(Snapshots, date);

        public List<string> Validate()
        {
            var errors = new List<string>();
            EntityOrigins.ValidateId(Origin, Id, errors);
            EntityOrigins.Validate(Origin, Provenance, errors);
            ValueChecks.Required(GameModuleId, "jeu manquant", errors);
            ExternalIds?.Validate(errors);
            ValueChecks.Required(DefaultName, "nom manquant", errors);
            if (ShortName != null && ShortName.Trim().Length == 0) errors.Add("abréviation vide");

            foreach (var name in FormerNames)
            {
                if (name != null && string.IsNullOrWhiteSpace(name.DefaultName)) errors.Add("ancien nom vide");
            }

            DatedPeriods.Validate(FormerNames, "anciens noms", false, errors);

            var aliases = new HashSet<string>();
            foreach (var alias in Aliases)
            {
                if (string.IsNullOrWhiteSpace(alias)) errors.Add("autre nom vide");
                else if (!aliases.Add(alias)) errors.Add("autre nom en double : " + alias);
            }

            ValueChecks.Required(RegionId, "région manquante", errors);
            if (CountryCode != null && !IsoCodes.IsTwoLetterCode(CountryCode)) errors.Add("code pays invalide « " + CountryCode + " »");
            if (FoundedOn != null && !FoundedOn.Value.IsSet) errors.Add("fondation écrite mais vide");
            if (DissolvedOn != null && !DissolvedOn.Value.IsSet) errors.Add("dissolution écrite mais vide");
            if (FoundedOn != null && DissolvedOn != null && FoundedOn.Value.IsSet && DissolvedOn.Value.IsSet &&
                DissolvedOn.Value.LatestExclusive.AddDays(-1) <= FoundedOn.Value.Earliest)
            {
                errors.Add("dissolution (" + DissolvedOn.Value + ") au plus tôt à la fondation (" + FoundedOn.Value + ")");
            }

            if (ParentOrganizationId != null && (ParentOrganizationId.Trim().Length == 0 || ParentOrganizationId == Id))
            {
                errors.Add("structure mère vide ou égale à la structure elle-même");
            }

            ValidateSnapshots(errors);
            errors.AddRange(Provenance.ValidateRequired(Provenance));
            return errors;
        }

        private static bool IsSourced(Provenance provenance) => provenance != null && provenance.Status == ProvenanceStatus.Sourced;

        private void ValidateSnapshots(List<string> errors)
        {
            bool real = Origin == EntityOrigin.Real;
            Common.Snapshots.Validate(Snapshots, "instantanés", false, errors);
            if (Origin == EntityOrigin.Custom && Snapshots.Count > 0)
            {
                errors.Add("une structure personnalisée de pack est un gabarit, sans instantané : son état se choisit à la création de partie");
            }

            foreach (var snapshot in Snapshots)
            {
                if (snapshot == null) continue;
                snapshot.Validate(errors);
                string label = "instantané " + Common.Snapshots.Label(snapshot.AsOf);
                DateTime? asOf = snapshot.AsOf;
                if (asOf != null && FoundedOn != null && FoundedOn.Value.IsSet && asOf.Value < FoundedOn.Value.Earliest)
                {
                    errors.Add(label + " : avant la fondation (" + FoundedOn.Value + ")");
                }

                if (asOf != null && DissolvedOn != null && DissolvedOn.Value.IsSet && asOf.Value >= DissolvedOn.Value.LatestExclusive)
                {
                    errors.Add(label + " : après la dissolution (" + DissolvedOn.Value + ")");
                }

                if (!real) continue;

                // ADR-016 : l'état d'une structure réelle (finances, ADN, attentes) est documenté ou estimé, et le dit.
                if (snapshot.Provenance == null || (snapshot.Provenance.Status != ProvenanceStatus.Estimated && !IsSourced(snapshot.Provenance)))
                {
                    errors.Add(label + " : état d'une structure réelle sans provenance propre Estimated ou Sourced (ADR-016)");
                }

                // ADR-015 : sans source, rien n'affirme un conflit entre personnes réelles.
                // La provenance de l'instantané ne suffit pas : le bloc concerné porte la sienne, Sourced.
                if (snapshot.Climate != null && !IsSourced(snapshot.Climate.Provenance)) errors.Add(label + " : le climat du vestiaire d'une structure réelle exige sa propre provenance Sourced ; absent, l'appelant fournit un climat par défaut (ADR-015)");
                if (snapshot.Dna != null && snapshot.Dna.IglAuthority == IglAuthority.Contested && !IsSourced(snapshot.Dna.Provenance)) errors.Add(label + " : une autorité d'IGL contestée exige la provenance propre Sourced de l'ADN (ADR-015)");
            }
        }
    }

    /// <summary>Ancien nom d'une structure, daté.</summary>
    public sealed class OrganizationName : DatedPeriod
    {
        public string DefaultName { get; set; }
        public string ShortName { get; set; }
    }

    /// <summary>État d'une structure au départ d'une partie : ce dont hérite le manager en mode B.</summary>
    public sealed class OrganizationSnapshot : ISnapshot
    {
        /// <summary>Début de validité ; null = depuis toujours (premier instantané seulement).</summary>
        [MustBeWritten]
        public DateTime? AsOf { get; set; }

        /// <summary>Circuit de l'écosystème où joue l'équipe à cette date.</summary>
        public string CircuitId { get; set; }

        /// <summary>Points au classement régional à cette date ; null = inconnus (la simulation les reconstruit).</summary>
        public int? RankingPoints { get; set; }

        public long Cash { get; set; }

        /// <summary>Frais mensuels hors salaires des joueurs et du staff (gaming house, matériel, déplacements, administration).</summary>
        public long MonthlyUpkeep { get; set; }

        /// <summary>Budget de transferts : de l'ordre de plusieurs centaines de milliers de dollars pour un club du haut.</summary>
        public long TransferBudget { get; set; }

        /// <summary>Sponsors (identifiants neutres) ; référence non contrôlée avant le type Sponsor de la phase 5.</summary>
        public List<string> SponsorIds { get; set; } = new List<string>();

        /// <summary>Sans gaming house, les joueurs jouent depuis chez eux.</summary>
        public bool HasGamingHouse { get; set; }

        /// <summary>0..1 : notoriété auprès des joueurs, des sponsors et des organisateurs.</summary>
        public double Reputation { get; set; }

        public long FanBase { get; set; }

        /// <summary>Identité durable de l'équipe.</summary>
        public TeamDna Dna { get; set; }

        /// <summary>Climat du vestiaire au départ ; null = l'appelant fournit un climat par défaut (pour une structure réelle, présent seulement avec sa propre provenance Sourced).</summary>
        public TeamClimate Climate { get; set; }

        /// <summary>Attentes de la direction ; facultatives, exigées par le mode B.</summary>
        public BoardExpectations Expectations { get; set; }

        public Provenance Provenance { get; set; }

        public void Validate(List<string> errors)
        {
            string label = "instantané " + Common.Snapshots.Label(AsOf);
            ValueChecks.Required(CircuitId, label + " : circuit manquant", errors);
            if (RankingPoints != null && RankingPoints.Value < 0) errors.Add(label + " : points de classement négatifs");
            ValueChecks.NonNegative(Cash, label + " : trésorerie", errors);
            ValueChecks.NonNegative(MonthlyUpkeep, label + " : frais mensuels", errors);
            ValueChecks.NonNegative(TransferBudget, label + " : budget de transferts", errors);
            ValueChecks.NonNegative(FanBase, label + " : nombre de fans", errors);
            ValueChecks.Unit(Reputation, label + " : réputation", errors);
            var sponsors = new HashSet<string>();
            foreach (var sponsor in SponsorIds)
            {
                if (string.IsNullOrWhiteSpace(sponsor)) errors.Add(label + " : sponsor vide");
                else if (!sponsors.Add(sponsor)) errors.Add(label + " : sponsor en double : " + sponsor);
            }

            if (Dna == null) errors.Add(label + " : ADN manquant");
            else
            {
                foreach (var error in Dna.Validate()) errors.Add(label + " : " + error);
            }

            if (Climate != null)
            {
                foreach (var error in Climate.Validate()) errors.Add(label + " : " + error);
            }

            Expectations?.Validate(label, errors);
            Provenance.ValidateBlock(Provenance, label, errors);
        }
    }
}
