using System;
using System.Collections.Generic;
using EM.Sim.Core.Common;

namespace EM.Sim.Core.Teams
{
    public enum Playstyle
    {
        /// <summary>Style absent : refusé. Ne s'écrit jamais dans un fichier.</summary>
        Unknown = 0,

        /// <summary>Méthodique : exécutions, utilitaires, défauts lents.</summary>
        Structured = 1,

        /// <summary>Agressif : tempo, duels, confiance dans l'aim.</summary>
        Aggressive = 2,

        Hybrid = 3,

        /// <summary>Réactif : adaptation en cours de round.</summary>
        Reactive = 4,
    }

    public enum IglAuthority
    {
        /// <summary>Autorité absente : refusée. Ne s'écrit jamais dans un fichier.</summary>
        Unknown = 0,

        /// <summary>L'IGL décide seul : consignes très suivies, tensions si les résultats manquent.</summary>
        Dictatorial = 1,

        Collaborative = 2,

        /// <summary>Autorité contestée par une partie du roster.</summary>
        Contested = 3,
    }

    public enum HierarchyType
    {
        /// <summary>Hiérarchie absente : refusée. Ne s'écrit jamais dans un fichier.</summary>
        Unknown = 0,
        IglCentric = 1,
        StarCentric = 2,
        Flat = 3,
    }

    /// <summary>
    /// ADN d'une équipe : son identité durable (style, autorité de l'IGL, hiérarchie, rigidité du système), qui ne change
    /// qu'avec le roster ou le staff. L'état du vestiaire, lui, évolue chaque semaine : il est dans TeamClimate.
    /// </summary>
    public sealed class TeamDna
    {
        public Playstyle Playstyle { get; set; }
        public IglAuthority IglAuthority { get; set; }
        public HierarchyType Hierarchy { get; set; }

        /// <summary>0..1 : rigidité du système ; plus elle est haute, plus une recrue doit s'y plier.</summary>
        public double SystemRigidity { get; set; }

        /// <summary>Provenance propre à l'ADN : pour une structure réelle, une autorité d'IGL contestée l'exige Sourced.</summary>
        public Provenance Provenance { get; set; }

        public TeamDna Clone() => (TeamDna)MemberwiseClone();

        public List<string> Validate()
        {
            var errors = new List<string>();
            if (Playstyle == Playstyle.Unknown || !Enum.IsDefined(typeof(Playstyle), Playstyle)) errors.Add("style de jeu manquant ou inconnu");
            if (IglAuthority == IglAuthority.Unknown || !Enum.IsDefined(typeof(IglAuthority), IglAuthority)) errors.Add("autorité de l'IGL manquante ou inconnue");
            if (Hierarchy == HierarchyType.Unknown || !Enum.IsDefined(typeof(HierarchyType), Hierarchy)) errors.Add("hiérarchie manquante ou inconnue");
            ValueChecks.Unit(SystemRigidity, "rigidité du système", errors);
            Provenance.ValidateBlock(Provenance, "ADN", errors);
            return errors;
        }
    }

    /// <summary>
    /// Climat du vestiaire à une date (0..1) : cohésion, moral, tensions d'ego, crise, maturité des livres tactiques. C'est
    /// un état que la simulation fait évoluer ; dans les données, il ne décrit que le départ. Pour une structure réelle, il
    /// est absent (climat neutre) sauf source qui le documente (ADR-015, ADR-034).
    /// </summary>
    public sealed class TeamClimate
    {
        public double Cohesion { get; set; }
        public double Morale { get; set; }
        public double EgoTension { get; set; }

        /// <summary>Équipe en crise de résultats : pression accrue, tolérance réduite.</summary>
        public bool InCrisis { get; set; }

        /// <summary>Maturité du livre tactique par carte (0 = rien de rodé, 1 = playbook complet).</summary>
        public List<MapBook> MapBooks { get; set; } = new List<MapBook>();

        /// <summary>Provenance propre au climat : pour une structure réelle, un climat présent l'exige Sourced.</summary>
        public Provenance Provenance { get; set; }

        public TeamClimate Clone()
        {
            var copy = (TeamClimate)MemberwiseClone();
            copy.MapBooks = new List<MapBook>();
            foreach (var book in MapBooks) copy.MapBooks.Add(new MapBook { MapId = book.MapId, Maturity = book.Maturity });
            return copy;
        }

        public List<string> Validate()
        {
            var errors = new List<string>();
            ValueChecks.Unit(Cohesion, "cohésion", errors);
            ValueChecks.Unit(Morale, "moral", errors);
            ValueChecks.Unit(EgoTension, "tensions d'ego", errors);
            Provenance.ValidateBlock(Provenance, "climat", errors);
            var maps = new HashSet<string>();
            foreach (var book in MapBooks)
            {
                if (book == null || string.IsNullOrWhiteSpace(book.MapId))
                {
                    errors.Add("livre tactique sans carte");
                    continue;
                }

                if (!maps.Add(book.MapId)) errors.Add("livre tactique en double : " + book.MapId);
                ValueChecks.Unit(book.Maturity, "maturité du livre " + book.MapId, errors);
            }

            return errors;
        }
    }

    public sealed class MapBook
    {
        public string MapId { get; set; }
        public double Maturity { get; set; }
    }
}
