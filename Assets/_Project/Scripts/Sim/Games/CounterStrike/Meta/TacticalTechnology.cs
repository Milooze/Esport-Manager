using System;
using System.Collections.Generic;
using EM.Sim.Core.Common;
using EM.Sim.Core.Teams;
using EM.Sim.Games.CounterStrike.Rules;

namespace EM.Sim.Games.CounterStrike.Meta
{
    public enum TechnologyCategory
    {
        /// <summary>Catégorie absente : refusée. Ne s'écrit jamais dans un fichier.</summary>
        Unknown = 0,
        Tempo = 1,
        Utility = 2,
        Roles = 3,
        Economy = 4,
        Information = 5,
        Structure = 6,
    }

    /// <summary>Mécanique des règles datées (UtilityMechanics) sans laquelle une technologie n'existe pas.</summary>
    public enum RequiredMechanic
    {
        /// <summary>Mécanique absente : refusée. Ne s'écrit jamais dans un fichier.</summary>
        Unknown = 0,
        MolotovAvailable = 1,
        VolumetricSmokes = 2,
        HeClearsSmoke = 3,
    }

    /// <summary>
    /// Technologie tactique (WORLD_MODEL §2) : une idée de jeu que les équipes découvrent et adoptent. Elle apparaît à sa
    /// date historique (mode Histoire) ou par découverte aléatoire (mode Libre et futur). Ce type décrit l'arbre (prérequis,
    /// apparition, mécaniques requises, adoption) ; ses effets sur le round et sa sensibilité aux patchs viendront avec le
    /// moteur de round, dans une version suivante du schéma (ADR-034).
    /// </summary>
    public sealed class TacticalTechnology : IDataEntity
    {
        public int SchemaVersion { get; set; }
        public string Id { get; set; }
        public string DefaultName { get; set; }
        public TechnologyCategory Category { get; set; }

        /// <summary>Technologies à connaître avant celle-ci (sans cycle : vérifié par le catalogue).</summary>
        public List<string> Prerequisites { get; set; } = new List<string>();

        /// <summary>Apparition historique (mode Histoire) ; null = inconnue ou future.</summary>
        public PartialDate? IntroducedOn { get; set; }

        /// <summary>0..1 : chance de découverte par an (mode Libre et futur) ; null = seulement à sa date historique.</summary>
        public double? YearlyDiscoveryChance { get; set; }

        public List<RequiredMechanic> RequiredMechanics { get; set; } = new List<RequiredMechanic>();
        public AdoptionProfile Adoption { get; set; }
        public Provenance Provenance { get; set; }

        /// <summary>Vrai si les règles en vigueur offrent toutes les mécaniques requises.</summary>
        public bool IsPossibleUnder(UtilityMechanics utility)
        {
            if (utility == null) return RequiredMechanics.Count == 0;
            foreach (var mechanic in RequiredMechanics)
            {
                bool available = mechanic switch
                {
                    RequiredMechanic.MolotovAvailable => utility.MolotovAvailable,
                    RequiredMechanic.VolumetricSmokes => utility.VolumetricSmokes,
                    RequiredMechanic.HeClearsSmoke => utility.HeClearsSmoke,
                    _ => false,
                };
                if (!available) return false;
            }

            return true;
        }

        public List<string> Validate()
        {
            var errors = new List<string>();
            ValueChecks.Required(Id, "identifiant manquant", errors);
            ValueChecks.Required(DefaultName, "nom manquant", errors);
            if (Category == TechnologyCategory.Unknown) errors.Add("catégorie manquante ou Unknown");
            else if (!Enum.IsDefined(typeof(TechnologyCategory), Category)) errors.Add("catégorie inconnue");

            var prerequisites = new HashSet<string>();
            foreach (var prerequisite in Prerequisites)
            {
                if (string.IsNullOrWhiteSpace(prerequisite)) errors.Add("prérequis vide");
                else if (prerequisite == Id) errors.Add("la technologie se requiert elle-même");
                else if (!prerequisites.Add(prerequisite)) errors.Add("prérequis en double : " + prerequisite);
            }

            bool hasDate = IntroducedOn != null && IntroducedOn.Value.IsSet;
            if (IntroducedOn != null && !IntroducedOn.Value.IsSet) errors.Add("date d'apparition écrite mais vide");
            if (YearlyDiscoveryChance != null) ValueChecks.Unit(YearlyDiscoveryChance.Value, "chance de découverte annuelle", errors);
            if (!hasDate && YearlyDiscoveryChance == null) errors.Add("ni date d'apparition historique ni chance de découverte");

            var mechanics = new HashSet<RequiredMechanic>();
            foreach (var mechanic in RequiredMechanics)
            {
                if (mechanic == RequiredMechanic.Unknown || !Enum.IsDefined(typeof(RequiredMechanic), mechanic)) errors.Add("mécanique requise inconnue");
                else if (!mechanics.Add(mechanic)) errors.Add("mécanique requise en double : " + mechanic);
            }

            if (Adoption == null) errors.Add("adoption manquante");
            else Adoption.Validate(errors);

            errors.AddRange(Provenance.ValidateRequired(Provenance));
            return errors;
        }
    }

    /// <summary>Difficulté d'apprentissage et styles de jeu qui adoptent la technologie plus vite (ADN de l'équipe).</summary>
    public sealed class AdoptionProfile
    {
        /// <summary>Semaines d'entraînement pour la maîtriser, sans coach ni analyste.</summary>
        public int WeeksToLearn { get; set; }

        public List<Playstyle> PlaystyleAffinity { get; set; } = new List<Playstyle>();

        public void Validate(List<string> errors)
        {
            if (WeeksToLearn < 1) errors.Add("adoption : au moins une semaine d'apprentissage");
            var styles = new HashSet<Playstyle>();
            foreach (var style in PlaystyleAffinity)
            {
                if (!Enum.IsDefined(typeof(Playstyle), style)) errors.Add("adoption : style de jeu inconnu");
                else if (!styles.Add(style)) errors.Add("adoption : style de jeu en double : " + style);
            }
        }
    }
}
