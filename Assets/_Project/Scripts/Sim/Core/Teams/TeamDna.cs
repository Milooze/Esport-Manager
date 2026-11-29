using System.Collections.Generic;

namespace EM.Sim.Core.Teams
{
    public enum Playstyle
    {
        /// <summary>Méthodique : exécutions, utilitaires, défauts lents.</summary>
        Structured = 0,

        /// <summary>Agressif : tempo, duels, confiance dans l'aim.</summary>
        Aggressive = 1,

        Hybrid = 2,

        /// <summary>Réactif : adaptation en cours de round.</summary>
        Reactive = 3,
    }

    public enum IglAuthority
    {
        /// <summary>L'IGL décide seul : consignes très suivies, tensions si les résultats manquent.</summary>
        Dictatorial = 0,

        Collaborative = 1,

        /// <summary>Autorité contestée par une partie du roster.</summary>
        Contested = 2,
    }

    public enum HierarchyType
    {
        IglCentric = 0,
        StarCentric = 1,
        Flat = 2,
    }

    /// <summary>
    /// ADN d'une équipe établie (mode B) : fonctionnement interne, hiérarchie, stratégies rodées.
    /// Valeurs 0..1. Pour une équipe réelle, chaque valeur est sourcée ou marquée estimée dans Data/.
    /// </summary>
    public sealed class TeamDna
    {
        public Playstyle Playstyle { get; set; }
        public IglAuthority IglAuthority { get; set; }
        public HierarchyType Hierarchy { get; set; }

        /// <summary>Rigidité du système : plus elle est haute, plus une recrue doit s'y plier.</summary>
        public double SystemRigidity { get; set; }

        public double Cohesion { get; set; }
        public double Morale { get; set; }
        public double EgoTension { get; set; }

        /// <summary>Équipe en crise de résultats : pression accrue, tolérance réduite.</summary>
        public bool InCrisis { get; set; }

        /// <summary>Maturité du livre tactique par carte (0 = rien de rodé, 1 = playbook complet).</summary>
        public List<MapBook> MapBooks { get; set; } = new List<MapBook>();

        public TeamDna Clone()
        {
            var copy = (TeamDna)MemberwiseClone();
            copy.MapBooks = new List<MapBook>();
            foreach (var book in MapBooks) copy.MapBooks.Add(new MapBook { MapId = book.MapId, Maturity = book.Maturity });
            return copy;
        }

        public List<string> Validate()
        {
            var errors = new List<string>();
            CheckUnit(SystemRigidity, "rigidité du système", errors);
            CheckUnit(Cohesion, "cohésion", errors);
            CheckUnit(Morale, "moral", errors);
            CheckUnit(EgoTension, "tensions d'ego", errors);
            foreach (var book in MapBooks) CheckUnit(book.Maturity, "maturité du livre " + book.MapId, errors);
            return errors;
        }

        private static void CheckUnit(double value, string label, List<string> errors)
        {
            // Écrit ainsi pour refuser aussi NaN.
            if (!(value >= 0 && value <= 1)) errors.Add(label + " hors de [0, 1]");
        }
    }

    public sealed class MapBook
    {
        public string MapId { get; set; }
        public double Maturity { get; set; }
    }
}
