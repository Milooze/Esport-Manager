using System;
using System.Collections.Generic;
using EM.Sim.Core.Common;

namespace EM.Sim.Core.People
{
    /// <summary>
    /// Joueur (DATA_SCHEMA, ADR-034) : identité, naissance, profil actuel, historique d'équipes, attributs datés, et deux
    /// blocs protégés (personnalité, tempérament). Pour un joueur réel (ADR-015) : aucun défaut, blocs protégés absents ou
    /// documentés, attributs toujours estimés ; les champs que les sources ne donnent pas (naissance, profil, attributs)
    /// peuvent manquer, et la simulation les déduit alors selon une méthode écrite. Un joueur personnalisé d'un pack est un
    /// gabarit : sans équipe, avec un seul bloc d'attributs valable depuis toujours.
    /// </summary>
    public sealed class Player : IOriginEntity
    {
        public int SchemaVersion { get; set; }
        public string Id { get; set; }
        public EntityOrigin Origin { get; set; }
        public string GameModuleId { get; set; }
        public ExternalIds ExternalIds { get; set; }
        public PersonIdentity Identity { get; set; }

        /// <summary>Naissance ; facultative pour un joueur réel (souvent absente des sources), l'année seule sinon.</summary>
        public Birth Birth { get; set; }

        /// <summary>Rôles actuels ; facultatif pour un joueur réel (ADR-040 : occupation et langues vont dans Details).</summary>
        public PlayerProfile Profile { get; set; }

        /// <summary>
        /// Occupation et langues (ADR-040), avec leur provenance propre : requises pour une entité non réelle, facultatives
        /// pour un joueur réel, et alors interdites dans Data/ (un complément de pack les apporte).
        /// </summary>
        public PlayerDetails Details { get; set; }

        /// <summary>Historique d'équipes : seule source de vérité des rosters.</summary>
        public List<PlayerMembership> Memberships { get; set; } = new List<PlayerMembership>();

        /// <summary>Niveau de jeu daté (instantanés) ; facultatif pour un joueur réel.</summary>
        public List<PlayerRatings> Ratings { get; set; } = new List<PlayerRatings>();

        /// <summary>Traits de caractère ; null = non documentés (la partie tire des traits de fiction, ADR-037).</summary>
        public PersonalityProfile Personality { get; set; }

        /// <summary>Tempérament en match ; null = non documenté (la partie tire des traits de fiction, ADR-037).</summary>
        public TemperamentProfile Temperament { get; set; }

        /// <summary>Défauts marqués : joueurs fictifs, générés ou personnalisés seulement.</summary>
        public List<Flaw> Flaws { get; set; } = new List<Flaw>();

        public Provenance Provenance { get; set; }


        /// <summary>Attributs en vigueur à une date ; null si aucun instantané ne la couvre.</summary>
        public PlayerRatings RatingsAt(DateTime date) => Snapshots.At(Ratings, date);

        /// <summary>Appartenances qui couvrent une date (bornes résolues au premier jour possible).</summary>
        public List<PlayerMembership> MembershipsAt(DateTime date)
        {
            var result = new List<PlayerMembership>();
            foreach (var membership in Memberships)
            {
                if (membership != null && membership.Covers(date)) result.Add(membership);
            }

            return result;
        }

        public List<string> Validate()
        {
            var errors = new List<string>();
            bool real = Origin == EntityOrigin.Real;
            EntityOrigins.ValidateId(Origin, Id, errors);
            EntityOrigins.Validate(Origin, Provenance, errors);
            ValueChecks.Required(GameModuleId, "jeu manquant", errors);
            ExternalIds?.Validate(errors);

            if (Identity == null) errors.Add("identité manquante");
            else Identity.Validate(errors);

            if (Birth != null) Birth.Validate(Origin, errors);
            else if (!real) errors.Add("naissance manquante");

            if (Profile != null) Profile.Validate(Origin, errors);
            else if (!real) errors.Add("profil manquant");

            if (Details != null) Details.Validate(Origin, errors);
            else if (!real) errors.Add("détails manquants (occupation et langues)");

            foreach (var membership in Memberships)
            {
                if (membership == null) errors.Add("appartenance vide");
                else membership.Validate(Origin, errors);
            }

            DatedPeriods.Validate(Memberships, "appartenances", true, errors);
            if (Origin == EntityOrigin.Custom && Memberships.Count > 0) errors.Add("un joueur personnalisé de pack est un gabarit, sans équipe : l'affectation se fait dans la partie");
            ValidateRatings(errors);

            if (Personality != null) Personality.Validate(Origin, errors);
            else if (!real) errors.Add("personnalité manquante");
            if (Temperament != null) Temperament.Validate(Origin, errors);
            else if (!real) errors.Add("tempérament manquant");

            var flaws = new HashSet<Flaw>();
            foreach (var flaw in Flaws)
            {
                if (!Enum.IsDefined(typeof(Flaw), flaw)) errors.Add("défaut inconnu");
                else if (!flaws.Add(flaw)) errors.Add("défaut en double : " + flaw);
            }

            if (real && Flaws.Count > 0) errors.Add("un joueur réel n'a aucun défaut (ADR-015)");
            errors.AddRange(Provenance.ValidateRequired(Provenance));
            return errors;
        }

        private void ValidateRatings(List<string> errors)
        {
            bool real = Origin == EntityOrigin.Real;
            Snapshots.Validate(Ratings, "attributs", !real, errors);
            if (Origin == EntityOrigin.Custom && (Ratings.Count != 1 || Ratings[0]?.AsOf != null))
            {
                errors.Add("un joueur personnalisé de pack a un seul bloc d'attributs, valable depuis toujours (asOf absent)");
            }

            foreach (var ratings in Ratings)
            {
                if (ratings == null) continue;
                ratings.Validate(errors);
                var effective = Provenance.Effective(ratings.Provenance, Provenance);
                if (real && (effective == null || effective.Status != ProvenanceStatus.Estimated))
                {
                    errors.Add("attributs " + Snapshots.Label(ratings.AsOf) + " : un attribut de joueur réel est une estimation (provenance Estimated avec sa méthode)");
                }
            }
        }
    }

    /// <summary>
    /// Profil actuel (à la date de référence du pack) : les rôles. Ils se déduisent souvent plus qu'ils ne se lisent
    /// (« rifler ») : le bloc porte donc sa propre provenance pour une personne réelle.
    /// </summary>
    public sealed class PlayerProfile
    {
        /// <summary>Rôles ; un seul principal.</summary>
        public List<RoleAssignment> Roles { get; set; } = new List<RoleAssignment>();

        public Provenance Provenance { get; set; }

        public void Validate(EntityOrigin origin, List<string> errors)
        {
            bool real = origin == EntityOrigin.Real;
            ValidateRoles(Roles, real, errors);
            Provenance.ValidateBlock(Provenance, "profil", errors);
            if (real && (Provenance == null || (Provenance.Status != ProvenanceStatus.Estimated && Provenance.Status != ProvenanceStatus.Sourced)))
            {
                errors.Add("profil d'une personne réelle sans provenance propre Estimated ou Sourced");
            }
        }

        internal static void ValidateRoles(List<RoleAssignment> roles, bool real, List<string> errors)
        {
            if (roles == null || roles.Count == 0)
            {
                if (!real) errors.Add("profil : aucun rôle");
                return;
            }

            var seen = new HashSet<PlayerRole>();
            int primary = 0;
            foreach (var role in roles)
            {
                if (role == null)
                {
                    errors.Add("profil : rôle vide");
                    continue;
                }

                if (role.Role == PlayerRole.Unknown) errors.Add("profil : rôle manquant ou Unknown");
                else if (!Enum.IsDefined(typeof(PlayerRole), role.Role)) errors.Add("profil : rôle inconnu");
                else if (!seen.Add(role.Role)) errors.Add("profil : rôle en double : " + role.Role);
                if (role.Primary) primary++;
            }

            if (primary != 1) errors.Add("profil : il faut exactement un rôle principal (lu : " + primary + ")");
        }
    }

    /// <summary>
    /// Détails d'un joueur (ADR-040) : occupation et langues. Souvent déduites (langues tirées de la nationalité,
    /// occupation du palier), parfois vie privée (études, emploi hors esport) : interdits dans Data/ pour une personne
    /// réelle, ils vivent dans un complément de pack. Le bloc porte sa provenance propre, jamais héritée.
    /// </summary>
    public sealed class PlayerDetails
    {
        /// <summary>Occupation ; null = inconnue (joueur réel).</summary>
        public Occupation? Occupation { get; set; }

        /// <summary>Codes langue ISO 639-1.</summary>
        public List<string> Languages { get; set; } = new List<string>();

        public Provenance Provenance { get; set; }

        public void Validate(EntityOrigin origin, List<string> errors)
        {
            bool real = origin == EntityOrigin.Real;
            if (Occupation == null)
            {
                if (!real) errors.Add("détails : occupation manquante");
            }
            else if (!Enum.IsDefined(typeof(Occupation), Occupation.Value)) errors.Add("détails : occupation inconnue");

            IsoCodes.CheckList(Languages, "détails : langues", !real, errors);
            Provenance.ValidateBlock(Provenance, "détails", errors);
            if (real && (Provenance == null || (Provenance.Status != ProvenanceStatus.Estimated && Provenance.Status != ProvenanceStatus.Sourced)))
            {
                errors.Add("détails d'une personne réelle sans provenance propre Estimated ou Sourced");
            }
        }
    }

    public sealed class RoleAssignment
    {
        public PlayerRole Role { get; set; }
        public bool Primary { get; set; }
    }

    /// <summary>
    /// Appartenance à une équipe pendant une période. Une équipe du monde simulé se désigne par son identifiant ; une
    /// équipe hors du monde simulé (ancienne, d'une autre région) par son seul nom, jamais simulée.
    /// </summary>
    public sealed class PlayerMembership : DatedPeriod
    {
        public string OrganizationId { get; set; }

        /// <summary>Nom d'une équipe hors du monde simulé ; exclusif d'OrganizationId.</summary>
        public string OrganizationName { get; set; }

        public MembershipStatus Status { get; set; }
        public ContractTerms Contract { get; set; }
        public Provenance Provenance { get; set; }

        public bool IsOutsideWorld => string.IsNullOrWhiteSpace(OrganizationId);

        public void Validate(EntityOrigin origin, List<string> errors)
        {
            string label = "appartenance " + (OrganizationId ?? OrganizationName ?? "?") + (ValidFrom.IsSet ? " (" + ValidFrom + ")" : string.Empty);
            bool hasId = !string.IsNullOrWhiteSpace(OrganizationId);
            bool hasName = !string.IsNullOrWhiteSpace(OrganizationName);
            if (hasId == hasName) errors.Add(label + " : il faut l'identifiant d'une équipe du monde simulé ou le nom d'une équipe hors du monde, l'un ou l'autre");
            if (Status == MembershipStatus.Unknown) errors.Add(label + " : statut manquant ou Unknown");
            else if (!Enum.IsDefined(typeof(MembershipStatus), Status)) errors.Add(label + " : statut inconnu");
            Contract?.Validate(label + " : contrat", origin, errors);
            Provenance.ValidateBlock(Provenance, label, errors);
        }
    }

    /// <summary>Niveau de jeu d'un joueur à une date, de 1 à 20 (WORLD_MODEL §1, GDD §5).</summary>
    public sealed class PlayerRatings : ISnapshot
    {
        /// <summary>Début de validité ; null = depuis toujours (premier instantané seulement).</summary>
        [MustBeWritten]
        public DateTime? AsOf { get; set; }

        public TechnicalAttributes Technical { get; set; }
        public MentalAttributes Mental { get; set; }
        public PhysicalAttributes Physical { get; set; }
        public HiddenAttributes Hidden { get; set; }

        /// <summary>Familiarité avec chaque rôle tenu (1 à 20) ; facultative, déduite de l'historique des rôles si absente.</summary>
        public List<RoleFamiliarity> RoleFamiliarity { get; set; } = new List<RoleFamiliarity>();

        public Provenance Provenance { get; set; }

        public void Validate(List<string> errors)
        {
            string label = "attributs " + Snapshots.Label(AsOf);
            var roles = new HashSet<PlayerRole>();
            foreach (var familiarity in RoleFamiliarity)
            {
                if (familiarity == null)
                {
                    errors.Add(label + " : familiarité de rôle vide");
                    continue;
                }

                if (familiarity.Role == PlayerRole.Unknown || !Enum.IsDefined(typeof(PlayerRole), familiarity.Role)) errors.Add(label + " : familiarité d'un rôle manquant ou inconnu");
                else if (!roles.Add(familiarity.Role)) errors.Add(label + " : familiarité en double pour " + familiarity.Role);
                AttributeScale.Check(familiarity.Level, label + " : familiarité " + familiarity.Role, errors);
            }

            if (Technical == null) errors.Add(label + " : techniques manquants");
            else Technical.Validate(label, errors);
            if (Mental == null) errors.Add(label + " : mentaux manquants");
            else Mental.Validate(label, errors);
            if (Physical == null) errors.Add(label + " : physiques manquants");
            else Physical.Validate(label, errors);
            if (Hidden == null) errors.Add(label + " : cachés manquants");
            else Hidden.Validate(label, errors);
            Provenance.ValidateBlock(Provenance, label, errors);
        }
    }

    /// <summary>Aisance d'un joueur dans un rôle (1 à 20) : un fusilier placé en sniper perd en efficacité.</summary>
    public sealed class RoleFamiliarity
    {
        public PlayerRole Role { get; set; }
        public double Level { get; set; }
    }

    public sealed class TechnicalAttributes
    {
        public double Aim { get; set; }
        public double Reflexes { get; set; }
        public double RecoilControl { get; set; }
        public double Positioning { get; set; }
        public double Utility { get; set; }
        public double GameSense { get; set; }
        public double Communication { get; set; }

        /// <summary>Maniement de l'AWP : ce qui distingue un tireur d'élite d'un bon fusilier.</summary>
        public double Awp { get; set; }

        public void Validate(string label, List<string> errors)
        {
            AttributeScale.Check(Aim, label + " : visée", errors);
            AttributeScale.Check(Reflexes, label + " : réflexes", errors);
            AttributeScale.Check(RecoilControl, label + " : contrôle du recul", errors);
            AttributeScale.Check(Positioning, label + " : positionnement", errors);
            AttributeScale.Check(Utility, label + " : utilitaires", errors);
            AttributeScale.Check(GameSense, label + " : lecture du jeu", errors);
            AttributeScale.Check(Communication, label + " : communication", errors);
            AttributeScale.Check(Awp, label + " : AWP", errors);
        }
    }

    /// <summary>Attributs mentaux de jeu ; le sang-froid est dans le tempérament, bloc protégé.</summary>
    public sealed class MentalAttributes
    {
        public double Leadership { get; set; }
        public double Adaptability { get; set; }

        public void Validate(string label, List<string> errors)
        {
            AttributeScale.Check(Leadership, label + " : leadership", errors);
            AttributeScale.Check(Adaptability, label + " : adaptabilité", errors);
        }
    }

    public sealed class PhysicalAttributes
    {
        /// <summary>Endurance sur une longue série ou un long événement.</summary>
        public double Stamina { get; set; }

        /// <summary>Résistance au déclin avec l'âge.</summary>
        public double Longevity { get; set; }

        public void Validate(string label, List<string> errors)
        {
            AttributeScale.Check(Stamina, label + " : endurance", errors);
            AttributeScale.Check(Longevity, label + " : longévité", errors);
        }
    }

    /// <summary>Attributs que le manager ne voit pas directement (révélés par le scouting ou le menu F1).</summary>
    public sealed class HiddenAttributes
    {
        /// <summary>Plafond de progression.</summary>
        public double Potential { get; set; }

        public void Validate(string label, List<string> errors)
        {
            AttributeScale.Check(Potential, label + " : potentiel", errors);
        }
    }
}
