using System;
using System.Collections.Generic;
using EM.Data.Json;
using EM.Sim.Core.People;
using EM.Sim.Core.Ratings;

namespace EM.Tests.Fixtures
{
    /// <summary>
    /// Modèle de niveau de test (ADR-042), aux poids dyadiques (exacts en binaire) : un profil plat donne exactement sa
    /// valeur. Des valeurs de test, pas celles de Data/world/rating-models/.
    /// </summary>
    public static class TestRatings
    {
        /// <summary>Niveaux visés par les tests (échelle 1 à 20).</summary>
        public static readonly double[] Levels = { 1, 5, 7.5, 10, 15, 20 };

        /// <summary>Niveaux cibles du budget d'attributs.</summary>
        public static readonly double[] Targets = { 1, 5, 10, 15, 20 };

        /// <summary>Niveau des comparaisons de forme du profil type.</summary>
        public const double TypicalLevel = 15;

        /// <summary>Pas du balayage des niveaux de 1 à 20 (profils types de tous les niveaux, pas seulement les entiers).</summary>
        public const double LevelStep = 0.25;

        /// <summary>Graine des profils tirés.</summary>
        public const ulong Seed = 12345;

        /// <summary>Nombre de profils tirés.</summary>
        public const int Draws = 1000;

        /// <summary>Part de la couche IGL du modèle de test.</summary>
        public const double IglShare = 0.25;

        /// <summary>Tolérance de calcul : sommes exactes en binaire, ou presque.</summary>
        public const double Exact = 1e-12;

        /// <summary>Tolérance de l'ajustement d'un profil à une cible.</summary>
        public const double FitTolerance = 1e-9;

        /// <summary>
        /// Rifler : Aim 0,25, six autres attributs à 0,125, Awp et Leadership à 0. Sniper : Awp 0,5, Aim, Reflexes,
        /// Positioning et GameSense à 0,125. Les autres rôles reprennent le vecteur du Rifler, avec leur attribut clé. Couche
        /// IGL : Leadership 0,75, GameSense et Communication 0,125, part 0,25. Familiarité 15, 3, 15, 8, 1 ; profil 6, 1, 2.
        /// </summary>
        public static RatingModel Model() => new RatingModel
        {
            SchemaVersion = DataSchema.CurrentVersion,
            Id = "modele-test",
            GameModuleId = "cs",
            ValidFrom = null,
            Roles =
            {
                RiflerShape(PlayerRole.Rifler, LevelAttribute.Aim),
                RiflerShape(PlayerRole.Entry, LevelAttribute.Reflexes),
                RiflerShape(PlayerRole.SecondEntry, LevelAttribute.Aim),
                RiflerShape(PlayerRole.Support, LevelAttribute.Utility),
                RiflerShape(PlayerRole.Lurker, LevelAttribute.Positioning),
                new RoleWeights
                {
                    Role = PlayerRole.Sniper,
                    KeyAttribute = LevelAttribute.Awp,
                    Weights = Vector(0.125, 0.125, 0, 0.125, 0, 0.125, 0, 0.5, 0),
                },
            },
            Igl = new IglLayer
            {
                Share = IglShare,
                DefaultPosition = PlayerRole.Rifler,
                KeyAttribute = LevelAttribute.Leadership,
                Weights = Vector(0, 0, 0, 0, 0, 0.125, 0.125, 0, 0.75),
            },
            Familiarity = new FamiliarityRules
            {
                FullFamiliarity = 15,
                MaxPenalty = 3,
                HeldRoleDefault = 15,
                RelatedRoleDefault = 8,
                OtherRoleDefault = 1,
                RelatedRoles = { PlayerRole.Rifler, PlayerRole.Entry, PlayerRole.SecondEntry, PlayerRole.Support, PlayerRole.Lurker },
            },
            Profile = new ProfileRules { MaxSpread = 6, KeyAttributeMaxBelow = 1, TypicalTilt = 2 },
            Provenance = TestWorld.TestProvenance(),
        };

        /// <summary>Les douze clés : six positions, sans puis avec la couche IGL.</summary>
        public static List<RoleKey> AllKeys()
        {
            var keys = new List<RoleKey>();
            foreach (var position in RatingModel.PositionRoles) keys.Add(new RoleKey(position, false));
            foreach (var position in RatingModel.PositionRoles) keys.Add(new RoleKey(position, true));
            return keys;
        }

        /// <summary>Poids des neuf attributs, dans l'ordre de l'énumération.</summary>
        public static List<AttributeWeight> Vector(params double[] weights)
        {
            if (weights.Length != LevelAttributes.Count) throw new ArgumentException("neuf poids attendus");
            var result = new List<AttributeWeight>();
            for (int i = 0; i < weights.Length; i++) result.Add(new AttributeWeight { Attribute = LevelAttributes.All[i], Weight = weights[i] });
            return result;
        }

        /// <summary>Profil plat à une valeur, sauf les attributs donnés.</summary>
        public static AttributeVector Profile(double flat, params (LevelAttribute Attribute, double Value)[] changes)
        {
            var vector = AttributeVector.Flat(flat);
            foreach (var change in changes) vector[change.Attribute] = change.Value;
            return vector;
        }

        private static RoleWeights RiflerShape(PlayerRole role, LevelAttribute key) => new RoleWeights
        {
            Role = role,
            KeyAttribute = key,
            Weights = Vector(0.25, 0.125, 0.125, 0.125, 0.125, 0.125, 0.125, 0, 0),
        };
    }
}
