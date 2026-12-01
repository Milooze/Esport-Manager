using System.Collections.Generic;
using EM.Sim.Core.Common;

namespace EM.Sim.Core.People
{
    /// <summary>Rôle d'un joueur dans un FPS tactique ; un joueur a un rôle principal et d'éventuels rôles secondaires.</summary>
    public enum PlayerRole
    {
        /// <summary>Rôle absent : refusé. Ne s'écrit jamais dans un fichier.</summary>
        Unknown = 0,

        /// <summary>Fusilier sans spécialité connue (« Rifler » des sources).</summary>
        Rifler = 1,

        /// <summary>Premier à entrer sur un site.</summary>
        Entry = 2,

        SecondEntry = 3,
        Support = 4,
        Lurker = 5,

        /// <summary>Tireur d'élite (AWPer).</summary>
        Sniper = 6,

        /// <summary>Capitaine qui dirige en jeu (IGL).</summary>
        InGameLeader = 7,
    }

    /// <summary>Situation d'un joueur dans une équipe pendant une période.</summary>
    public enum MembershipStatus
    {
        /// <summary>Statut absent : refusé. Ne s'écrit jamais dans un fichier.</summary>
        Unknown = 0,

        /// <summary>Titulaire (ou remplaçant régulier de l'effectif).</summary>
        Active = 1,

        /// <summary>Sur le banc, encore sous contrat.</summary>
        Benched = 2,

        /// <summary>Remplaçant temporaire, le temps d'un ou de quelques tournois.</summary>
        StandIn = 3,

        /// <summary>Prêté par une autre structure, qui garde son contrat.</summary>
        Loan = 4,

        /// <summary>Inactif (pause, effectif mis en sommeil).</summary>
        Inactive = 5,
    }

    /// <summary>Poste d'un membre du staff (GDD §5).</summary>
    public enum StaffPosition
    {
        /// <summary>Poste absent : refusé. Ne s'écrit jamais dans un fichier.</summary>
        Unknown = 0,

        /// <summary>Entraîneur principal (« Coach » des sources).</summary>
        Coach = 1,

        AssistantCoach = 2,
        Analyst = 3,

        /// <summary>Préparateur mental ou de performance.</summary>
        PerformanceCoach = 4,

        /// <summary>Recruteur.</summary>
        Scout = 5,

        /// <summary>Kinésithérapeute.</summary>
        Physio = 6,

        /// <summary>Manager d'équipe et pôle business.</summary>
        Manager = 7,
    }

    /// <summary>
    /// Faits d'identité d'une personne. Le pseudo courant est obligatoire ; les autres pseudos connus restent dans Aliases,
    /// sans date, faute de source qui les date. Les langues, souvent déduites, vont dans le profil, qui a sa provenance.
    /// </summary>
    public sealed class PersonIdentity
    {
        /// <summary>Pseudo courant (à la date de référence du pack).</summary>
        public string Nickname { get; set; }

        /// <summary>Autres pseudos connus, non datés : ils servent à retrouver la personne dans les sources.</summary>
        public List<string> Aliases { get; set; } = new List<string>();

        public string GivenName { get; set; }
        public string FamilyName { get; set; }

        /// <summary>Codes pays ISO 3166-1 alpha-2, au moins un.</summary>
        public List<string> Nationalities { get; set; } = new List<string>();

        public Provenance Provenance { get; set; }

        public void Validate(List<string> errors)
        {
            ValueChecks.Required(Nickname, "pseudo manquant", errors);
            var aliases = new HashSet<string>();
            foreach (var alias in Aliases)
            {
                if (string.IsNullOrWhiteSpace(alias)) errors.Add("pseudo secondaire vide");
                else if (alias == Nickname) errors.Add("pseudo secondaire identique au pseudo courant : " + alias);
                else if (!aliases.Add(alias)) errors.Add("pseudo secondaire en double : " + alias);
            }

            if (GivenName != null && GivenName.Trim().Length == 0) errors.Add("prénom vide");
            if (FamilyName != null && FamilyName.Trim().Length == 0) errors.Add("nom de famille vide");
            IsoCodes.CheckList(Nationalities, "nationalités", true, errors);
            Provenance.ValidateBlock(Provenance, "identité", errors);
        }
    }

    /// <summary>
    /// Naissance : la date peut n'être connue qu'à l'année ou au mois. Pour une personne réelle, le schéma ne garde que
    /// l'année, seule utile à la simulation (ADR-034 : données personnelles réduites au nécessaire).
    /// </summary>
    public sealed class Birth
    {
        public PartialDate Date { get; set; }
        public Provenance Provenance { get; set; }

        public void Validate(EntityOrigin origin, List<string> errors)
        {
            if (!Date.IsSet) errors.Add("naissance : date manquante");
            else if (origin == EntityOrigin.Real && Date.Precision != DatePrecision.Year) errors.Add("naissance d'une personne réelle : l'année seule (« AAAA »)");
            Provenance.ValidateBlock(Provenance, "naissance", errors);
        }
    }

    /// <summary>Trait de caractère (personnalité) ou de tempérament en match, pour désigner celui que prouve une source.</summary>
    public enum PersonalityTrait
    {
        /// <summary>Trait absent : refusé. Ne s'écrit jamais dans un fichier.</summary>
        Unknown = 0,

        Ambition = 1,
        Ego = 2,
        Discipline = 3,
        Professionalism = 4,
        Loyalty = 5,
        Sportsmanship = 6,
        SelfControl = 7,
        Provocation = 8,
        Sociability = 9,
        Composure = 10,
        Consistency = 11,
        BigMatch = 12,
    }

    /// <summary>Sources qui documentent un trait précis d'une personne réelle (ADR-035 : une preuve par trait).</summary>
    public sealed class TraitEvidence
    {
        public PersonalityTrait Trait { get; set; }

        /// <summary>« Titre, URL, consulté le AAAA-MM-JJ » : au moins une, qui cite un comportement public documenté.</summary>
        public List<string> Sources { get; set; } = new List<string>();
    }

    /// <summary>
    /// Traits de caractère, de 1 à 20 (10 = neutre) ; null = non documenté, la partie tire alors une valeur de fiction
    /// (ADR-037). Une entité non réelle les écrit tous. Pour une personne réelle (ADR-035), le bloc est absent ou porte une
    /// provenance Sourced et, pour chaque trait renseigné, une preuve (Evidence) qui cite un comportement public
    /// documenté ; un trait sans preuve reste null.
    /// </summary>
    public sealed class PersonalityProfile
    {
        public double? Ambition { get; set; }
        public double? Ego { get; set; }
        public double? Discipline { get; set; }
        public double? Professionalism { get; set; }
        public double? Loyalty { get; set; }

        /// <summary>Fair-play : comportement dans la défaite et envers l'adversaire (bas = mauvais perdant).</summary>
        public double? Sportsmanship { get; set; }

        /// <summary>Maîtrise de soi hors du jeu (bas = impulsif).</summary>
        public double? SelfControl { get; set; }

        /// <summary>Goût de la provocation et du trash talk (haut = provocateur).</summary>
        public double? Provocation { get; set; }

        /// <summary>Sociabilité : ouverture aux autres, aux médias (bas = réservé, timide).</summary>
        public double? Sociability { get; set; }

        public Provenance Provenance { get; set; }

        /// <summary>Preuves par trait, pour une personne réelle.</summary>
        public List<TraitEvidence> Evidence { get; set; } = new List<TraitEvidence>();

        /// <summary>Traits d'une personne fictive dont rien n'est documenté : tous à la valeur neutre.</summary>
        public static PersonalityProfile Neutral() => new PersonalityProfile
        {
            Ambition = AttributeScale.Neutral,
            Ego = AttributeScale.Neutral,
            Discipline = AttributeScale.Neutral,
            Professionalism = AttributeScale.Neutral,
            Loyalty = AttributeScale.Neutral,
            Sportsmanship = AttributeScale.Neutral,
            SelfControl = AttributeScale.Neutral,
            Provocation = AttributeScale.Neutral,
            Sociability = AttributeScale.Neutral,
        };

        public void Validate(EntityOrigin origin, List<string> errors)
        {
            var traits = new[]
            {
                new TraitValue(PersonalityTrait.Ambition, Ambition, "ambition"),
                new TraitValue(PersonalityTrait.Ego, Ego, "ego"),
                new TraitValue(PersonalityTrait.Discipline, Discipline, "discipline"),
                new TraitValue(PersonalityTrait.Professionalism, Professionalism, "professionnalisme"),
                new TraitValue(PersonalityTrait.Loyalty, Loyalty, "loyauté"),
                new TraitValue(PersonalityTrait.Sportsmanship, Sportsmanship, "fair-play"),
                new TraitValue(PersonalityTrait.SelfControl, SelfControl, "maîtrise de soi"),
                new TraitValue(PersonalityTrait.Provocation, Provocation, "provocation"),
                new TraitValue(PersonalityTrait.Sociability, Sociability, "sociabilité"),
            };
            ProtectedBlocks.ValidateTraits(traits, Evidence, Provenance, origin, "personnalité", errors);
        }
    }

    /// <summary>
    /// Tempérament en match, de 1 à 20 : sang-froid, régularité, tenue dans les grands matchs. Mêmes règles que la
    /// personnalité : traits null = non documentés ; pour une personne réelle, bloc absent ou Sourced avec une preuve par trait.
    /// </summary>
    public sealed class TemperamentProfile
    {
        public double? Composure { get; set; }
        public double? Consistency { get; set; }

        /// <summary>Tenue dans les grands matchs.</summary>
        public double? BigMatch { get; set; }

        public Provenance Provenance { get; set; }

        /// <summary>Preuves par trait, pour une personne réelle.</summary>
        public List<TraitEvidence> Evidence { get; set; } = new List<TraitEvidence>();

        public static TemperamentProfile Neutral() => new TemperamentProfile
        {
            Composure = AttributeScale.Neutral,
            Consistency = AttributeScale.Neutral,
            BigMatch = AttributeScale.Neutral,
        };

        public void Validate(EntityOrigin origin, List<string> errors)
        {
            var traits = new[]
            {
                new TraitValue(PersonalityTrait.Composure, Composure, "sang-froid"),
                new TraitValue(PersonalityTrait.Consistency, Consistency, "régularité"),
                new TraitValue(PersonalityTrait.BigMatch, BigMatch, "grands matchs"),
            };
            ProtectedBlocks.ValidateTraits(traits, Evidence, Provenance, origin, "tempérament", errors);
        }
    }

    /// <summary>Un trait d'un bloc de caractère, avec sa valeur (null = non documenté) et son libellé.</summary>
    public readonly struct TraitValue
    {
        public TraitValue(PersonalityTrait trait, double? value, string label)
        {
            Trait = trait;
            Value = value;
            Label = label;
        }

        public PersonalityTrait Trait { get; }
        public double? Value { get; }
        public string Label { get; }
    }

    /// <summary>Règle des blocs protégés (caractère, comportement, relations) d'une personne ou d'une structure réelle.</summary>
    public static class ProtectedBlocks
    {
        public static void Validate(Provenance provenance, EntityOrigin origin, string block, List<string> errors)
        {
            Provenance.ValidateBlock(provenance, block, errors);
            if (origin == EntityOrigin.Real && (provenance == null || provenance.Status != ProvenanceStatus.Sourced))
            {
                errors.Add(block + " d'une personne réelle : bloc absent (traits de fiction tirés par la partie) ou provenance Sourced qui cite des faits publics (ADR-035)");
            }
        }

        /// <summary>
        /// Traits d'un bloc de caractère : échelle de 1 à 20 ; non réel, tous renseignés ; réel, provenance Sourced, au
        /// moins un trait renseigné, une entrée de preuve avec au moins une source pour chaque trait renseigné et aucune
        /// pour un trait null.
        /// </summary>
        public static void ValidateTraits(TraitValue[] traits, List<TraitEvidence> evidence, Provenance provenance, EntityOrigin origin, string block, List<string> errors)
        {
            Validate(provenance, origin, block, errors);
            bool real = origin == EntityOrigin.Real;
            int written = 0;
            foreach (var trait in traits)
            {
                if (trait.Value != null)
                {
                    written++;
                    AttributeScale.Check(trait.Value.Value, block + " : " + trait.Label, errors);
                }
                else if (!real) errors.Add(block + " : " + trait.Label + " manquant (tous les traits d'une entité non réelle sont écrits)");
            }

            var seen = new HashSet<PersonalityTrait>();
            foreach (var entry in evidence ?? new List<TraitEvidence>())
            {
                if (entry == null)
                {
                    errors.Add(block + " : preuve vide");
                    continue;
                }

                TraitValue match = default;
                bool known = false;
                foreach (var trait in traits)
                {
                    if (trait.Trait == entry.Trait)
                    {
                        match = trait;
                        known = true;
                    }
                }

                if (!known) errors.Add(block + " : preuve pour un trait étranger à ce bloc : " + entry.Trait);
                else if (!seen.Add(entry.Trait)) errors.Add(block + " : preuve en double pour " + match.Label);
                else if (match.Value == null) errors.Add(block + " : preuve pour " + match.Label + ", qui n'est pas renseigné");
                if (!real) errors.Add(block + " : une preuve n'a de sens que pour une personne réelle");
                if (known && !HasSource(entry.Sources)) errors.Add(block + " : preuve de " + match.Label + " sans source");
            }

            if (!real) return;
            if (written == 0) errors.Add(block + " d'une personne réelle : aucun trait renseigné (bloc à retirer)");
            foreach (var trait in traits)
            {
                if (trait.Value != null && !seen.Contains(trait.Trait)) errors.Add(block + " : " + trait.Label + " sans preuve (une source par trait renseigné)");
            }
        }

        private static bool HasSource(List<string> sources)
        {
            if (sources == null) return false;
            foreach (var source in sources)
            {
                if (!string.IsNullOrWhiteSpace(source)) return true;
            }

            return false;
        }
    }

    /// <summary>Contrat d'une personne avec une structure ; les montants inconnus restent nuls, jamais 0.</summary>
    public sealed class ContractTerms
    {
        /// <summary>Amateur, SemiPro ou Professional ; None (absence de contrat) n'a pas de sens ici.</summary>
        public ContractStatus Status { get; set; }

        /// <summary>Salaire mensuel en dollars US ; null = inconnu.</summary>
        public long? MonthlySalary { get; set; }

        /// <summary>Fin du contrat ; null = inconnue.</summary>
        public PartialDate? Expires { get; set; }

        /// <summary>Clause de départ en dollars US ; null = inconnue ou absente.</summary>
        public long? Buyout { get; set; }

        public Provenance Provenance { get; set; }

        public void Validate(string label, EntityOrigin origin, List<string> errors)
        {
            if (Status == ContractStatus.None) errors.Add(label + " : statut de contrat manquant ou None");
            else if (!System.Enum.IsDefined(typeof(ContractStatus), Status)) errors.Add(label + " : statut de contrat inconnu");
            if (MonthlySalary != null) ValueChecks.NonNegative(MonthlySalary.Value, label + " : salaire", errors);
            if (Buyout != null) ValueChecks.NonNegative(Buyout.Value, label + " : clause de départ", errors);
            if (Expires != null && !Expires.Value.IsSet) errors.Add(label + " : fin de contrat écrite mais vide");
            Provenance.ValidateBlock(Provenance, label, errors);

            // Les contrats ne sont presque jamais publics : celui d'une personne réelle dit toujours d'où il vient.
            if (origin == EntityOrigin.Real && (Provenance == null || (Provenance.Status != ProvenanceStatus.Estimated && Provenance.Status != ProvenanceStatus.Sourced)))
            {
                errors.Add(label + " : contrat d'une personne réelle sans provenance propre Estimated ou Sourced");
            }
        }
    }
}
