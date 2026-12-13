using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using EM.Sim.Core.People;

namespace EM.Sim.Core.Ratings
{
    /// <summary>
    /// Attribut qui compte dans le niveau global (ADR-042) : les huit attributs techniques et le leadership. Adaptabilité,
    /// endurance, longévité, potentiel, personnalité et tempérament n'en font pas partie.
    /// </summary>
    public enum LevelAttribute
    {
        /// <summary>Attribut absent : refusé. Ne s'écrit jamais dans un fichier.</summary>
        Unknown = 0,

        Aim = 1,
        Reflexes = 2,
        RecoilControl = 3,
        Positioning = 4,
        Utility = 5,
        GameSense = 6,
        Communication = 7,
        Awp = 8,

        /// <summary>Ne pèse que dans la couche IGL du modèle.</summary>
        Leadership = 9,
    }

    /// <summary>Liste ordonnée des attributs du niveau, et lecture ou écriture dans un instantané d'attributs.</summary>
    public static class LevelAttributes
    {
        private static readonly LevelAttribute[] Ordered =
        {
            LevelAttribute.Aim, LevelAttribute.Reflexes, LevelAttribute.RecoilControl, LevelAttribute.Positioning,
            LevelAttribute.Utility, LevelAttribute.GameSense, LevelAttribute.Communication, LevelAttribute.Awp,
            LevelAttribute.Leadership,
        };

        /// <summary>Les neuf attributs, dans l'ordre de l'énumération : l'ordre de tout calcul du niveau.</summary>
        public static IReadOnlyList<LevelAttribute> All { get; } = new ReadOnlyCollection<LevelAttribute>(Ordered);

        /// <summary>Nombre d'attributs du niveau.</summary>
        public static int Count => Ordered.Length;

        /// <summary>Vrai pour un des neuf attributs (ni Unknown, ni valeur hors de l'énumération).</summary>
        public static bool IsDefined(LevelAttribute attribute) => attribute >= LevelAttribute.Aim && attribute <= LevelAttribute.Leadership;

        /// <summary>Rang de l'attribut dans <see cref="All"/>, de 0 à 8.</summary>
        public static int Index(LevelAttribute attribute)
        {
            if (!IsDefined(attribute)) throw new ArgumentOutOfRangeException(nameof(attribute), attribute, "Attribut du niveau manquant ou inconnu.");
            return attribute - LevelAttribute.Aim;
        }

        /// <summary>Valeur d'un attribut dans un instantané ; les blocs techniques et mentaux sont requis.</summary>
        public static double Get(PlayerRatings ratings, LevelAttribute attribute)
        {
            RequireBlocks(ratings);
            switch (attribute)
            {
                case LevelAttribute.Aim: return ratings.Technical.Aim;
                case LevelAttribute.Reflexes: return ratings.Technical.Reflexes;
                case LevelAttribute.RecoilControl: return ratings.Technical.RecoilControl;
                case LevelAttribute.Positioning: return ratings.Technical.Positioning;
                case LevelAttribute.Utility: return ratings.Technical.Utility;
                case LevelAttribute.GameSense: return ratings.Technical.GameSense;
                case LevelAttribute.Communication: return ratings.Technical.Communication;
                case LevelAttribute.Awp: return ratings.Technical.Awp;
                case LevelAttribute.Leadership: return ratings.Mental.Leadership;
                default: throw new ArgumentOutOfRangeException(nameof(attribute), attribute, "Attribut du niveau manquant ou inconnu.");
            }
        }

        /// <summary>Écrit un attribut dans un instantané ; ne touche à aucun autre champ.</summary>
        public static void Set(PlayerRatings ratings, LevelAttribute attribute, double value)
        {
            RequireBlocks(ratings);
            switch (attribute)
            {
                case LevelAttribute.Aim: ratings.Technical.Aim = value; break;
                case LevelAttribute.Reflexes: ratings.Technical.Reflexes = value; break;
                case LevelAttribute.RecoilControl: ratings.Technical.RecoilControl = value; break;
                case LevelAttribute.Positioning: ratings.Technical.Positioning = value; break;
                case LevelAttribute.Utility: ratings.Technical.Utility = value; break;
                case LevelAttribute.GameSense: ratings.Technical.GameSense = value; break;
                case LevelAttribute.Communication: ratings.Technical.Communication = value; break;
                case LevelAttribute.Awp: ratings.Technical.Awp = value; break;
                case LevelAttribute.Leadership: ratings.Mental.Leadership = value; break;
                default: throw new ArgumentOutOfRangeException(nameof(attribute), attribute, "Attribut du niveau manquant ou inconnu.");
            }
        }

        private static void RequireBlocks(PlayerRatings ratings)
        {
            if (ratings == null) throw new ArgumentNullException(nameof(ratings));
            if (ratings.Technical == null || ratings.Mental == null)
            {
                throw new ArgumentException("Instantané d'attributs sans bloc technique ou mental : le niveau ne se calcule pas.", nameof(ratings));
            }
        }
    }
}
