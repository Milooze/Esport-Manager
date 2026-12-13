using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using EM.Sim.Core.Common;
using EM.Sim.Core.Diagnostics;
using EM.Sim.Core.People;

namespace EM.Sim.Core.Ratings
{
    /// <summary>
    /// Calcul du niveau global (ADR-042) : moyenne pondérée des neuf attributs du niveau selon la clé de rôle, sans malus
    /// de familiarité ; le niveau dans un rôle retire ensuite la pénalité de familiarité. Le modèle est validé et lu une
    /// seule fois, à la construction (les douze vecteurs résolus sont précalculés) : le modifier ensuite ne change rien.
    /// Aucune horloge, aucun tirage : même entrée, même résultat, au bit près.
    /// </summary>
    public sealed class RatingCalculator
    {
        /// <summary>Catégorie des entrées du journal des décisions.</summary>
        public const string LogCategory = "Niveau";

        private readonly Dictionary<RoleKey, Resolved> _resolved = new Dictionary<RoleKey, Resolved>();
        private readonly double _iglShare;
        private readonly PlayerRole _defaultPosition;
        private readonly double _fullFamiliarity;
        private readonly double _maxPenalty;
        private readonly double _heldRoleDefault;
        private readonly double _relatedRoleDefault;
        private readonly double _otherRoleDefault;
        private readonly HashSet<PlayerRole> _relatedRoles;

        public RatingCalculator(RatingModel model)
        {
            if (model == null) throw new ArgumentNullException(nameof(model));
            var errors = model.Validate();
            if (errors.Count > 0) throw new ArgumentException("Modèle de niveau invalide (" + model.Id + ") : " + string.Join(" ; ", errors), nameof(model));

            Model = model;
            _iglShare = model.Igl.Share;
            _defaultPosition = model.Igl.DefaultPosition;
            _fullFamiliarity = model.Familiarity.FullFamiliarity;
            _maxPenalty = model.Familiarity.MaxPenalty;
            _heldRoleDefault = model.Familiarity.HeldRoleDefault;
            _relatedRoleDefault = model.Familiarity.RelatedRoleDefault;
            _otherRoleDefault = model.Familiarity.OtherRoleDefault;
            _relatedRoles = new HashSet<PlayerRole>(model.Familiarity.RelatedRoles);
            MaxSpread = model.Profile.MaxSpread;
            KeyAttributeMaxBelow = model.Profile.KeyAttributeMaxBelow;
            TypicalTilt = model.Profile.TypicalTilt;

            double[] igl = ToArray(model.Igl.Weights);
            foreach (var role in model.Roles)
            {
                double[] position = ToArray(role.Weights);
                _resolved[new RoleKey(role.Role, false)] = new Resolved(position, role.KeyAttribute);
                var mixed = new double[position.Length];
                for (int i = 0; i < mixed.Length; i++) mixed[i] = ((1 - _iglShare) * position[i]) + (_iglShare * igl[i]);
                _resolved[new RoleKey(role.Role, true)] = new Resolved(mixed, model.Igl.KeyAttribute);
            }
        }

        public RatingModel Model { get; }

        /// <summary>Écart maximal d'un attribut au niveau (règles du profil, lues à la construction).</summary>
        internal double MaxSpread { get; }

        internal double KeyAttributeMaxBelow { get; }

        internal double TypicalTilt { get; }

        /// <summary>Les neuf poids résolus d'une clé, dans l'ordre de <see cref="LevelAttributes.All"/>.</summary>
        public IReadOnlyList<double> Weights(RoleKey key) => Get(key).View;

        /// <summary>Attribut clé d'une clé : celui du rôle, ou celui de la couche pour un IGL.</summary>
        public LevelAttribute KeyAttribute(RoleKey key) => Get(key).Key;

        /// <summary>Niveau global : somme des poids résolus fois les attributs, dans l'ordre fixe, sans malus de familiarité.</summary>
        public double Level(AttributeVector attributes, RoleKey key)
        {
            if (attributes == null) throw new ArgumentNullException(nameof(attributes));
            return Sum(Get(key).Values, attributes);
        }

        /// <summary>Niveau et contribution de chaque attribut (« pourquoi 15,3 ? ») ; une entrée « Niveau » au journal si fourni.</summary>
        public LevelBreakdown Explain(AttributeVector attributes, RoleKey key, DecisionLog log = null)
        {
            if (attributes == null) throw new ArgumentNullException(nameof(attributes));
            var weights = Get(key).Values;
            var contributions = new List<LevelContribution>(weights.Length);
            for (int i = 0; i < weights.Length; i++)
            {
                double value = attributes.At(i);
                contributions.Add(new LevelContribution(LevelAttributes.All[i], value, weights[i], weights[i] * value));
            }

            var breakdown = new LevelBreakdown(key, Sum(weights, attributes), contributions);
            if (log != null) log.Add(LogCategory, Describe(breakdown));
            return breakdown;
        }

        /// <summary>
        /// Familiarité d'un joueur avec un rôle : la valeur écrite dans l'instantané, sinon une valeur par défaut du modèle :
        /// rôle tenu (rôle du profil, ou position que lui donne sa clé, la position par défaut sans profil), rôle voisin
        /// d'un rôle tenu, autre rôle.
        /// </summary>
        public double Familiarity(PlayerRatings ratings, PlayerProfile profile, PlayerRole role) => ReadFamiliarity(ratings, profile, role, out _);

        /// <summary>
        /// Pénalité de niveau d'une familiarité f, avec T le seuil de pleine familiarité : MaxPenalty × (T − f) / (T − 1),
        /// bornée à [0, MaxPenalty] (une familiarité sous 1, hors de l'échelle, ne coûte pas plus que 1).
        /// </summary>
        public double FamiliarityPenalty(double familiarity)
        {
            if (double.IsNaN(familiarity)) throw new ArgumentOutOfRangeException(nameof(familiarity), familiarity, "Familiarité invalide.");
            double ratio = (_fullFamiliarity - familiarity) / (_fullFamiliarity - AttributeScale.Min);
            if (ratio <= 0) return 0;
            if (ratio >= 1) return _maxPenalty;
            return _maxPenalty * ratio;
        }

        /// <summary>
        /// Niveau dans un rôle : niveau global moins la pénalité de familiarité de la position ; pour un IGL,
        /// (1 − part) × pénalité de la position + part × pénalité d'InGameLeader. Borné en bas à l'échelle (1).
        /// </summary>
        public double LevelInRole(PlayerRatings ratings, PlayerProfile profile, RoleKey key) => ExplainInRole(ratings, profile, key).LevelInRole;

        /// <summary>
        /// Niveau dans un rôle expliqué (« pourquoi 12 en sniper ? ») : niveau global, familiarité de la position (et
        /// d'InGameLeader pour un IGL) avec son origine (valeur écrite ou défaut du modèle) et sa pénalité, pénalité
        /// retenue, niveau dans le rôle et plancher éventuel ; une entrée « Niveau » au journal si fourni.
        /// </summary>
        public RoleLevelBreakdown ExplainInRole(PlayerRatings ratings, PlayerProfile profile, RoleKey key, DecisionLog log = null)
        {
            if (ratings == null) throw new ArgumentNullException(nameof(ratings));
            double level = Level(AttributeVector.From(ratings), key);
            var position = Reading(ratings, profile, key.Position);
            var calling = key.IsIgl ? Reading(ratings, profile, PlayerRole.InGameLeader) : null;
            double penalty = calling == null ? position.Penalty : ((1 - _iglShare) * position.Penalty) + (_iglShare * calling.Penalty);
            double raw = level - penalty;
            var breakdown = new RoleLevelBreakdown(key, level, position, calling, penalty, Math.Max(AttributeScale.Min, raw), raw < AttributeScale.Min);
            if (log != null) log.Add(LogCategory, Describe(breakdown, _iglShare));
            return breakdown;
        }

        /// <summary>Niveau global d'un joueur à une date : null sans instantané d'attributs en vigueur ; sinon sous la clé de son profil.</summary>
        public double? Overall(Player player, DateTime date)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            var ratings = player.RatingsAt(date);
            if (ratings == null) return null;
            return Level(AttributeVector.From(ratings), RoleKey.From(player.Profile, _defaultPosition));
        }

        /// <summary>Vecteur résolu d'une clé ; une clé hors du modèle (position Unknown ou InGameLeader) est refusée.</summary>
        internal double[] ResolvedWeights(RoleKey key) => Get(key).Values;

        private Resolved Get(RoleKey key)
        {
            if (!_resolved.TryGetValue(key, out var resolved))
            {
                throw new ArgumentException("Clé de rôle hors du modèle de niveau : " + key + " (la position doit être un rôle de position).", nameof(key));
            }

            return resolved;
        }

        private FamiliarityReading Reading(PlayerRatings ratings, PlayerProfile profile, PlayerRole role)
        {
            double value = ReadFamiliarity(ratings, profile, role, out var origin);
            return new FamiliarityReading(role, value, origin, FamiliarityPenalty(value));
        }

        private double ReadFamiliarity(PlayerRatings ratings, PlayerProfile profile, PlayerRole role, out FamiliarityOrigin origin)
        {
            if (role == PlayerRole.Unknown || !Enum.IsDefined(typeof(PlayerRole), role))
            {
                throw new ArgumentOutOfRangeException(nameof(role), role, "Rôle manquant ou inconnu.");
            }

            if (ratings?.RoleFamiliarity != null)
            {
                foreach (var familiarity in ratings.RoleFamiliarity)
                {
                    if (familiarity != null && familiarity.Role == role)
                    {
                        origin = FamiliarityOrigin.Written;
                        return familiarity.Level;
                    }
                }
            }

            var held = HeldRoles(profile);
            if (held.Contains(role))
            {
                origin = FamiliarityOrigin.HeldRole;
                return _heldRoleDefault;
            }

            if (_relatedRoles.Contains(role))
            {
                foreach (var heldRole in held)
                {
                    if (_relatedRoles.Contains(heldRole))
                    {
                        origin = FamiliarityOrigin.RelatedRole;
                        return _relatedRoleDefault;
                    }
                }
            }

            origin = FamiliarityOrigin.OtherRole;
            return _otherRoleDefault;
        }

        /// <summary>Rôles tenus : la position de la clé, puis les rôles du profil, dans l'ordre (une liste, pas un ensemble).</summary>
        private List<PlayerRole> HeldRoles(PlayerProfile profile)
        {
            var held = new List<PlayerRole> { RoleKey.From(profile, _defaultPosition).Position };
            if (profile?.Roles == null) return held;
            foreach (var role in profile.Roles)
            {
                if (role != null) held.Add(role.Role);
            }

            return held;
        }

        private static double Sum(double[] weights, AttributeVector attributes)
        {
            double sum = 0;
            for (int i = 0; i < weights.Length; i++) sum += weights[i] * attributes.At(i);
            return sum;
        }

        private static double[] ToArray(List<AttributeWeight> weights)
        {
            var result = new double[LevelAttributes.Count];
            foreach (var weight in weights) result[LevelAttributes.Index(weight.Attribute)] = weight.Weight;
            return result;
        }

        private static string Describe(LevelBreakdown breakdown)
        {
            var text = new StringBuilder();
            text.Append(string.Format(CultureInfo.InvariantCulture, "Clé {0} : niveau {1:0.00} =", breakdown.Key, breakdown.Level));
            bool first = true;
            foreach (var contribution in breakdown.Contributions)
            {
                if (contribution.Weight == 0) continue;
                text.Append(first ? " " : " + ");
                text.Append(string.Format(CultureInfo.InvariantCulture, "{0} {1:0.00} × {2:0.000}", contribution.Attribute, contribution.Value, contribution.Weight));
                first = false;
            }

            text.Append('.');
            return text.ToString();
        }

        private static string Describe(RoleLevelBreakdown breakdown, double iglShare)
        {
            var text = new StringBuilder();
            text.Append(string.Format(CultureInfo.InvariantCulture, "Clé {0} dans son rôle : niveau {1:0.00} ; ", breakdown.Key, breakdown.Level));
            Append(text, breakdown.Position);
            if (breakdown.Calling != null)
            {
                text.Append(" ; ");
                Append(text, breakdown.Calling);
                text.Append(string.Format(CultureInfo.InvariantCulture, " ; pénalité pondérée par la part IGL {0:0.00} : {1:0.00}", iglShare, breakdown.Penalty));
            }

            text.Append(string.Format(CultureInfo.InvariantCulture, " ; niveau dans le rôle {0:0.00}", breakdown.LevelInRole));
            if (breakdown.Floored) text.Append(" (bas de l'échelle)");
            text.Append('.');
            return text.ToString();
        }

        private static void Append(StringBuilder text, FamiliarityReading reading) =>
            text.Append(string.Format(CultureInfo.InvariantCulture, "familiarité {0} {1:0.00} ({2}), pénalité {3:0.00}", reading.Role, reading.Value, OriginLabel(reading.Origin), reading.Penalty));

        private static string OriginLabel(FamiliarityOrigin origin)
        {
            switch (origin)
            {
                case FamiliarityOrigin.Written: return "valeur écrite";
                case FamiliarityOrigin.HeldRole: return "défaut d'un rôle tenu";
                case FamiliarityOrigin.RelatedRole: return "défaut d'un rôle voisin";
                case FamiliarityOrigin.OtherRole: return "défaut d'un autre rôle";
                default: return origin.ToString();
            }
        }

        private sealed class Resolved
        {
            public Resolved(double[] values, LevelAttribute key)
            {
                Values = values;
                View = new ReadOnlyCollection<double>(values);
                Key = key;
            }

            public double[] Values { get; }
            public ReadOnlyCollection<double> View { get; }
            public LevelAttribute Key { get; }
        }
    }

    /// <summary>Contribution d'un attribut au niveau : sa valeur, son poids résolu et les points qu'il apporte (poids × valeur).</summary>
    public sealed class LevelContribution
    {
        internal LevelContribution(LevelAttribute attribute, double value, double weight, double points)
        {
            Attribute = attribute;
            Value = value;
            Weight = weight;
            Points = points;
        }

        public LevelAttribute Attribute { get; }
        public double Value { get; }
        public double Weight { get; }
        public double Points { get; }
    }

    /// <summary>Origine d'une familiarité lue : écrite dans l'instantané, ou défaut du modèle selon les rôles tenus.</summary>
    public enum FamiliarityOrigin
    {
        /// <summary>Origine absente : jamais produite par le calculateur.</summary>
        Unknown = 0,

        /// <summary>Valeur écrite dans l'instantané d'attributs.</summary>
        Written = 1,

        /// <summary>Défaut d'un rôle tenu (rôle du profil, ou position que donne la clé).</summary>
        HeldRole = 2,

        /// <summary>Défaut d'un rôle voisin d'un rôle tenu.</summary>
        RelatedRole = 3,

        /// <summary>Défaut d'un autre rôle.</summary>
        OtherRole = 4,
    }

    /// <summary>Familiarité lue pour un rôle : sa valeur, son origine et la pénalité de niveau qu'elle coûte.</summary>
    public sealed class FamiliarityReading
    {
        internal FamiliarityReading(PlayerRole role, double value, FamiliarityOrigin origin, double penalty)
        {
            Role = role;
            Value = value;
            Origin = origin;
            Penalty = penalty;
        }

        public PlayerRole Role { get; }
        public double Value { get; }
        public FamiliarityOrigin Origin { get; }
        public double Penalty { get; }
    }

    /// <summary>
    /// Niveau dans un rôle expliqué : la clé, le niveau global, la familiarité de la position et, pour un IGL, celle
    /// d'InGameLeader (null sinon), la pénalité retenue, le niveau dans le rôle et s'il a buté sur le bas de l'échelle.
    /// </summary>
    public sealed class RoleLevelBreakdown
    {
        internal RoleLevelBreakdown(RoleKey key, double level, FamiliarityReading position, FamiliarityReading calling, double penalty, double levelInRole, bool floored)
        {
            Key = key;
            Level = level;
            Position = position;
            Calling = calling;
            Penalty = penalty;
            LevelInRole = levelInRole;
            Floored = floored;
        }

        public RoleKey Key { get; }
        public double Level { get; }
        public FamiliarityReading Position { get; }
        public FamiliarityReading Calling { get; }
        public double Penalty { get; }
        public double LevelInRole { get; }
        public bool Floored { get; }
    }

    /// <summary>Niveau expliqué : la clé, le niveau, et les neuf contributions dans l'ordre de l'énumération.</summary>
    public sealed class LevelBreakdown
    {
        internal LevelBreakdown(RoleKey key, double level, List<LevelContribution> contributions)
        {
            Key = key;
            Level = level;
            Contributions = new ReadOnlyCollection<LevelContribution>(contributions);
        }

        public RoleKey Key { get; }
        public double Level { get; }
        public IReadOnlyList<LevelContribution> Contributions { get; }
    }
}
