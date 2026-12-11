using System;
using System.Collections.Generic;
using EM.Sim.Core.Common;

namespace EM.Sim.Core.People
{
    /// <summary>
    /// Membre du staff : identité, postes datés, attributs datés, personnalité (bloc protégé). Ses effets (entraînement,
    /// analyse, moral…) se calculent à partir de son poste et de ses attributs par des règles de la phase 5 ; ils ne
    /// s'écrivent pas ici. Pour une personne réelle, la gestion humaine, qui touche aux relations, reste neutre.
    /// </summary>
    public sealed class StaffMember : IOriginEntity
    {
        public int SchemaVersion { get; set; }
        public string Id { get; set; }
        public EntityOrigin Origin { get; set; }
        public string GameModuleId { get; set; }
        public ExternalIds ExternalIds { get; set; }
        public PersonIdentity Identity { get; set; }
        public Birth Birth { get; set; }

        /// <summary>Langues (ADR-040) : requises pour une entité non réelle, facultatives pour une personne réelle, et alors interdites dans Data/.</summary>
        public StaffDetails Details { get; set; }

        /// <summary>Fiche de joueur de la même personne, s'il y en a une (ancien joueur devenu coach).</summary>
        public string PlayerId { get; set; }

        /// <summary>Postes occupés : seule source de vérité du staff d'une structure.</summary>
        public List<StaffAssignment> Positions { get; set; } = new List<StaffAssignment>();

        /// <summary>Attributs datés ; facultatifs pour une personne réelle.</summary>
        public List<StaffRatings> Ratings { get; set; } = new List<StaffRatings>();

        /// <summary>Traits de caractère ; null = non documentés (la partie tire des traits de fiction, ADR-037).</summary>
        public PersonalityProfile Personality { get; set; }

        public Provenance Provenance { get; set; }


        public StaffRatings RatingsAt(DateTime date) => Snapshots.At(Ratings, date);

        public List<string> Validate()
        {
            var errors = new List<string>();
            bool real = Origin == EntityOrigin.Real;
            EntityOrigins.ValidateId(Origin, Id, errors);
            EntityOrigins.Validate(Origin, Provenance, errors);
            ValueChecks.Required(GameModuleId, "jeu manquant", errors);
            ExternalIds?.Validate(errors);
            if (PlayerId != null && PlayerId.Trim().Length == 0) errors.Add("identifiant de joueur vide");

            if (Identity == null) errors.Add("identité manquante");
            else Identity.Validate(errors);

            if (Birth != null) Birth.Validate(Origin, errors);
            else if (!real) errors.Add("naissance manquante");

            if (Details != null) Details.Validate(Origin, errors);
            else if (!real) errors.Add("détails manquants (langues)");

            foreach (var position in Positions)
            {
                if (position == null) errors.Add("poste vide");
                else position.Validate(Origin, errors);
            }

            DatedPeriods.Validate(Positions, "postes", true, errors);
            if (Origin == EntityOrigin.Custom && Positions.Count > 0) errors.Add("un membre du staff personnalisé de pack est un gabarit, sans poste : l'affectation se fait dans la partie");

            Snapshots.Validate(Ratings, "attributs", !real, errors);
            if (Origin == EntityOrigin.Custom && (Ratings.Count != 1 || Ratings[0]?.AsOf != null))
            {
                errors.Add("un membre du staff personnalisé de pack a un seul bloc d'attributs, valable depuis toujours (asOf absent)");
            }

            foreach (var ratings in Ratings)
            {
                if (ratings == null) continue;
                ratings.Validate(errors);
                if (!real) continue;
                var effective = Provenance.Effective(ratings.Provenance, Provenance);
                if (effective == null || effective.Status != ProvenanceStatus.Estimated)
                {
                    errors.Add("attributs " + Snapshots.Label(ratings.AsOf) + " : un attribut de personne réelle est une estimation (provenance Estimated avec sa méthode)");
                }

                if (ratings.ManManagement != AttributeScale.Neutral)
                {
                    errors.Add("attributs " + Snapshots.Label(ratings.AsOf) + " : gestion humaine d'une personne réelle neutre (10), faute de source (ADR-015)");
                }
            }

            if (Personality != null) Personality.Validate(Origin, errors);
            else if (!real) errors.Add("personnalité manquante");

            errors.AddRange(Provenance.ValidateRequired(Provenance));
            return errors;
        }
    }

    /// <summary>Détails d'un membre du staff (ADR-040) : ses langues, souvent déduites de sa nationalité ; provenance propre, jamais héritée.</summary>
    public sealed class StaffDetails
    {
        public List<string> Languages { get; set; } = new List<string>();
        public Provenance Provenance { get; set; }

        public void Validate(EntityOrigin origin, List<string> errors)
        {
            bool real = origin == EntityOrigin.Real;
            IsoCodes.CheckList(Languages, "détails : langues", !real, errors);
            Provenance.ValidateBlock(Provenance, "détails", errors);
            if (real && (Provenance == null || (Provenance.Status != ProvenanceStatus.Estimated && Provenance.Status != ProvenanceStatus.Sourced)))
            {
                errors.Add("détails d'une personne réelle sans provenance propre Estimated ou Sourced");
            }
        }
    }

    /// <summary>Poste occupé dans une structure pendant une période (même règle d'équipe que PlayerMembership).</summary>
    public sealed class StaffAssignment : DatedPeriod
    {
        public string OrganizationId { get; set; }

        /// <summary>Nom d'une structure hors du monde simulé ; exclusif d'OrganizationId.</summary>
        public string OrganizationName { get; set; }

        public StaffPosition Position { get; set; }
        public ContractTerms Contract { get; set; }
        public Provenance Provenance { get; set; }

        public bool IsOutsideWorld => string.IsNullOrWhiteSpace(OrganizationId);

        public void Validate(EntityOrigin origin, List<string> errors)
        {
            string label = "poste " + (OrganizationId ?? OrganizationName ?? "?") + (ValidFrom.IsSet ? " (" + ValidFrom + ")" : string.Empty);
            bool hasId = !string.IsNullOrWhiteSpace(OrganizationId);
            bool hasName = !string.IsNullOrWhiteSpace(OrganizationName);
            if (hasId == hasName) errors.Add(label + " : il faut l'identifiant d'une structure du monde simulé ou le nom d'une structure hors du monde, l'un ou l'autre");
            if (Position == StaffPosition.Unknown) errors.Add(label + " : poste manquant ou Unknown");
            else if (!Enum.IsDefined(typeof(StaffPosition), Position)) errors.Add(label + " : poste inconnu");
            Contract?.Validate(label + " : contrat", origin, errors);
            Provenance.ValidateBlock(Provenance, label, errors);
        }
    }

    /// <summary>Attributs d'un membre du staff à une date, de 1 à 20.</summary>
    public sealed class StaffRatings : ISnapshot
    {
        /// <summary>Début de validité ; null = depuis toujours (premier instantané seulement).</summary>
        [MustBeWritten]
        public DateTime? AsOf { get; set; }

        public double Tactics { get; set; }
        public double Training { get; set; }
        public double Analysis { get; set; }

        /// <summary>Gestion humaine : motivation, conflits, discours. Neutre pour une personne réelle.</summary>
        public double ManManagement { get; set; }

        public double MentalPreparation { get; set; }
        /// <summary>Soins : récupération de la fatigue et ralentissement du déclin de l'endurance (règles de la phase 5).</summary>
        public double Physiotherapy { get; set; }

        /// <summary>Jugement du niveau actuel d'un joueur (scouting).</summary>
        public double JudgingAbility { get; set; }

        /// <summary>Jugement du potentiel d'un joueur (scouting).</summary>
        public double JudgingPotential { get; set; }

        public double Negotiation { get; set; }
        public Provenance Provenance { get; set; }

        public void Validate(List<string> errors)
        {
            string label = "attributs " + Snapshots.Label(AsOf);
            AttributeScale.Check(Tactics, label + " : tactique", errors);
            AttributeScale.Check(Training, label + " : entraînement", errors);
            AttributeScale.Check(Analysis, label + " : analyse", errors);
            AttributeScale.Check(ManManagement, label + " : gestion humaine", errors);
            AttributeScale.Check(MentalPreparation, label + " : préparation mentale", errors);
            AttributeScale.Check(Physiotherapy, label + " : soins", errors);
            AttributeScale.Check(JudgingAbility, label + " : jugement du niveau", errors);
            AttributeScale.Check(JudgingPotential, label + " : jugement du potentiel", errors);
            AttributeScale.Check(Negotiation, label + " : négociation", errors);
            Provenance.ValidateBlock(Provenance, label, errors);
        }
    }
}
