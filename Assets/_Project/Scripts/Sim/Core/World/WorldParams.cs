using System.Collections.Generic;
using EM.Sim.Core.Common;

namespace EM.Sim.Core.World
{
    /// <summary>
    /// Paramètres d'une année documentée du monde (WORLD_MODEL, ADR-023) : niveau, sophistication tactique, et, par région
    /// et par palier, nombre d'équipes, niveau, salaires, dotations et taille des staffs. Sourcés ou estimés, jamais
    /// projetés : les années futures se calculent à la création de la partie, par scénario et avec la graine, à partir de
    /// la dernière année documentée (type de projection de la phase 5). Un fichier par jeu et par année.
    /// </summary>
    public sealed class WorldParams : IDataEntity
    {
        public int SchemaVersion { get; set; }
        public string Id { get; set; }
        public string GameModuleId { get; set; }
        public int Year { get; set; }

        public SkillFrontier SkillFrontier { get; set; }

        /// <summary>0..1 : maturité tactique de la scène.</summary>
        public double TacticalSophistication { get; set; }

        /// <summary>Paramètres par région compétitive, puis par palier.</summary>
        public List<RegionParams> Regions { get; set; } = new List<RegionParams>();

        /// <summary>Taille annuelle du marché des sponsors, en dollars US.</summary>
        public long SponsorMarket { get; set; }

        public Provenance Provenance { get; set; }

        public List<string> Validate()
        {
            var errors = new List<string>();
            ValueChecks.Required(Id, "identifiant manquant", errors);
            ValueChecks.Required(GameModuleId, "jeu manquant", errors);
            if (Year < 1999 || Year > 2200) errors.Add("année hors de [1999, 2200] : " + Year);
            if (SkillFrontier == null) errors.Add("frontière de niveau manquante");
            else SkillFrontier.Validate(errors);
            ValueChecks.Unit(TacticalSophistication, "sophistication tactique", errors);

            var regions = new HashSet<string>();
            foreach (var region in Regions)
            {
                if (region == null)
                {
                    errors.Add("région vide");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(region.RegionId)) errors.Add("région sans identifiant");
                else if (!regions.Add(region.RegionId)) errors.Add("région en double : " + region.RegionId);
                region.Validate(errors);
            }

            ValueChecks.NonNegative(SponsorMarket, "marché des sponsors", errors);
            errors.AddRange(Provenance.ValidateRequired(Provenance));
            return errors;
        }
    }

    /// <summary>
    /// Frontière de niveau d'une année (ADR-015, WORLD_MODEL §1) : niveau moyen et plafond des joueurs pros, sur l'échelle
    /// des attributs (1 à 20). Elle fixe la qualité des jeunes et des équipes générées.
    /// </summary>
    public sealed class SkillFrontier
    {
        public double Average { get; set; }
        public double Ceiling { get; set; }

        public void Validate(List<string> errors)
        {
            AttributeScale.CheckLevel(Average, "frontière de niveau : moyenne", errors);
            AttributeScale.CheckLevel(Ceiling, "frontière de niveau : plafond", errors);
            if (Average > Ceiling) errors.Add("frontière de niveau : moyenne au-dessus du plafond");
        }
    }

    public sealed class RegionParams
    {
        public string RegionId { get; set; }

        /// <summary>Paliers de la région (identifiants stables d'un écosystème moderne à l'autre).</summary>
        public List<TierParams> Tiers { get; set; } = new List<TierParams>();

        public void Validate(List<string> errors)
        {
            var tiers = new HashSet<string>();
            foreach (var tier in Tiers)
            {
                if (tier == null)
                {
                    errors.Add("région " + RegionId + " : palier vide");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(tier.TierId)) errors.Add("région " + RegionId + " : palier sans identifiant");
                else if (!tiers.Add(tier.TierId)) errors.Add("région " + RegionId + " : palier en double : " + tier.TierId);
                tier.Validate("région " + RegionId + ", palier " + tier.TierId, errors);
            }
        }
    }

    public sealed class TierParams
    {
        public string TierId { get; set; }

        /// <summary>Équipes du palier dans la région : ce que le générateur peuple.</summary>
        public int TeamCount { get; set; }

        /// <summary>Niveau moyen des joueurs du palier (1 à 20).</summary>
        public double AverageLevel { get; set; }

        public long MedianMonthlySalary { get; set; }

        /// <summary>Dotations distribuées dans le palier sur l'année, en dollars US.</summary>
        public long AnnualPrizeMoney { get; set; }

        /// <summary>Taille moyenne du staff d'une structure du palier.</summary>
        public double AverageStaffSize { get; set; }

        public void Validate(string label, List<string> errors)
        {
            if (TeamCount < 0) errors.Add(label + " : nombre d'équipes négatif");
            AttributeScale.CheckLevel(AverageLevel, label + " : niveau moyen", errors);
            ValueChecks.NonNegative(MedianMonthlySalary, label + " : salaire médian", errors);
            ValueChecks.NonNegative(AnnualPrizeMoney, label + " : dotations annuelles", errors);
            ValueChecks.NonNegative(AverageStaffSize, label + " : taille du staff", errors);
        }
    }
}
