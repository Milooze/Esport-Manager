using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using EM.Sim.Core.Common;
using EM.Sim.Core.People;

namespace EM.Sim.Core.Ratings
{
    /// <summary>
    /// Modèle du niveau global (ADR-042), chargé depuis Data/world/rating-models/ : un vecteur de poids par rôle de position,
    /// une couche IGL qui s'y ajoute, la pénalité de familiarité d'un rôle et les règles du budget d'attributs. Le niveau
    /// est une moyenne pondérée de neuf attributs, sur l'échelle des attributs (1 à 20). Le moteur de round ne le lit
    /// jamais : il lit les attributs. Un fichier par jeu et par date de début ; une ère antérieure ajoute un fichier daté.
    /// </summary>
    public sealed class RatingModel : IDataEntity
    {
        /// <summary>Libellé de la couche IGL dans les messages.</summary>
        internal const string IglLabel = "couche igl";

        private static readonly ReadOnlyCollection<PlayerRole> Positions = new ReadOnlyCollection<PlayerRole>(BuildPositions());

        public int SchemaVersion { get; set; }
        public string Id { get; set; }
        public string GameModuleId { get; set; }

        /// <summary>Début de validité ; null = depuis toujours. Écrit, null compris.</summary>
        [MustBeWritten]
        public DateTime? ValidFrom { get; set; }

        /// <summary>Un vecteur par rôle de position, chacun exactement une fois ; jamais InGameLeader.</summary>
        public List<RoleWeights> Roles { get; set; } = new List<RoleWeights>();

        public IglLayer Igl { get; set; }
        public FamiliarityRules Familiarity { get; set; }
        public ProfileRules Profile { get; set; }
        public Provenance Provenance { get; set; }

        /// <summary>Rôles de position : toutes les valeurs de PlayerRole sauf Unknown et InGameLeader, dans l'ordre de l'énumération.</summary>
        public static IReadOnlyList<PlayerRole> PositionRoles => Positions;

        /// <summary>Vrai pour un rôle de position (défini, ni Unknown, ni InGameLeader).</summary>
        public static bool IsPosition(PlayerRole role) =>
            role != PlayerRole.Unknown && role != PlayerRole.InGameLeader && Enum.IsDefined(typeof(PlayerRole), role);

        public List<string> Validate()
        {
            var errors = new List<string>();
            ValueChecks.Required(Id, "identifiant manquant", errors);
            ValueChecks.Required(GameModuleId, "jeu manquant", errors);
            ValidateRoles(errors);

            if (Igl == null) errors.Add("couche igl manquante");
            else Igl.Validate(errors);

            if (Familiarity == null) errors.Add("familiarité manquante");
            else Familiarity.Validate(errors);

            if (Profile == null) errors.Add("profil d'attributs manquant");
            else Profile.Validate(errors);

            errors.AddRange(Provenance.ValidateRequired(Provenance));
            return errors;
        }

        private void ValidateRoles(List<string> errors)
        {
            var seen = new HashSet<PlayerRole>();
            foreach (var role in Roles ?? new List<RoleWeights>())
            {
                if (role == null)
                {
                    errors.Add("rôle vide");
                    continue;
                }

                if (role.Role == PlayerRole.Unknown)
                {
                    errors.Add("rôle manquant ou Unknown");
                    continue;
                }

                if (!Enum.IsDefined(typeof(PlayerRole), role.Role))
                {
                    errors.Add("rôle inconnu");
                    continue;
                }

                if (role.Role == PlayerRole.InGameLeader)
                {
                    errors.Add("rôle InGameLeader : c'est la couche igl");
                    continue;
                }

                if (!seen.Add(role.Role))
                {
                    errors.Add("rôle " + role.Role + " en double");
                    continue;
                }

                string label = role.Role.ToString();
                var weights = WeightChecks.Validate(role.Weights, label, errors);
                if (weights[LevelAttributes.Index(LevelAttribute.Leadership)] > 0) errors.Add(label + " : le leadership ne pèse que dans la couche igl");
                WeightChecks.ValidateKey(role.KeyAttribute, weights, label, errors);
            }

            foreach (var position in Positions)
            {
                if (!seen.Contains(position)) errors.Add("rôle " + position + " manquant");
            }
        }

        private static PlayerRole[] BuildPositions()
        {
            var result = new List<PlayerRole>();
            foreach (PlayerRole role in Enum.GetValues(typeof(PlayerRole)))
            {
                if (IsPosition(role)) result.Add(role);
            }

            return result.ToArray();
        }
    }

    /// <summary>Poids d'un attribut dans un vecteur (fini, positif ou nul).</summary>
    public sealed class AttributeWeight
    {
        public LevelAttribute Attribute { get; set; }
        public double Weight { get; set; }
    }

    /// <summary>Vecteur d'un rôle de position : les neuf attributs, somme 1, leadership à 0 ; un attribut clé de poids positif.</summary>
    public sealed class RoleWeights
    {
        public PlayerRole Role { get; set; }

        /// <summary>Attribut qui définit le rôle (AWP du sniper…) : un profil où il est trop bas est impossible.</summary>
        public LevelAttribute KeyAttribute { get; set; }

        public List<AttributeWeight> Weights { get; set; } = new List<AttributeWeight>();
    }

    /// <summary>
    /// Couche IGL : s'ajoute à un rôle de position. Vecteur d'un IGL = (1 − part) × vecteur de la position + part × vecteur
    /// de la couche. Le leadership y pèse ; la position par défaut sert à un IGL sans autre rôle et à un joueur sans profil.
    /// </summary>
    public sealed class IglLayer
    {
        /// <summary>Part de la couche dans le vecteur d'un IGL, dans ]0, 1[.</summary>
        public double Share { get; set; }

        public PlayerRole DefaultPosition { get; set; }
        public LevelAttribute KeyAttribute { get; set; }
        public List<AttributeWeight> Weights { get; set; } = new List<AttributeWeight>();

        internal void Validate(List<string> errors)
        {
            if (!(Share > 0 && Share < 1)) errors.Add("couche igl : part hors de ]0, 1[");
            if (!RatingModel.IsPosition(DefaultPosition)) errors.Add("couche igl : position par défaut invalide");
            var weights = WeightChecks.Validate(Weights, RatingModel.IglLabel, errors);
            if (!(weights[LevelAttributes.Index(LevelAttribute.Leadership)] > 0)) errors.Add("couche igl : le leadership n'y pèse pas");
            WeightChecks.ValidateKey(KeyAttribute, weights, RatingModel.IglLabel, errors);
        }
    }

    /// <summary>
    /// Familiarité d'un rôle (1 à 20) : hors du niveau global. Le niveau dans un rôle perd une pénalité linéaire, nulle à
    /// partir de FullFamiliarity et égale à MaxPenalty pour une familiarité de 1. Sans familiarité écrite, les valeurs par
    /// défaut : rôle tenu, rôle voisin (les deux dans RelatedRoles), autre rôle.
    /// </summary>
    public sealed class FamiliarityRules
    {
        /// <summary>Familiarité à partir de laquelle la pénalité est nulle, dans ]1, 20].</summary>
        public double FullFamiliarity { get; set; }

        /// <summary>Pénalité de niveau pour une familiarité de 1.</summary>
        public double MaxPenalty { get; set; }

        public double HeldRoleDefault { get; set; }
        public double RelatedRoleDefault { get; set; }
        public double OtherRoleDefault { get; set; }

        /// <summary>Rôles de position voisins entre eux (les fusiliers) : passer de l'un à l'autre coûte peu.</summary>
        public List<PlayerRole> RelatedRoles { get; set; } = new List<PlayerRole>();

        internal void Validate(List<string> errors)
        {
            if (!(FullFamiliarity > AttributeScale.Min && FullFamiliarity <= AttributeScale.Max)) errors.Add("familiarité : seuil hors de ]1, 20]");
            if (!(MaxPenalty >= 0) || double.IsInfinity(MaxPenalty)) errors.Add("familiarité : pénalité maximale négative ou invalide");
            AttributeScale.Check(HeldRoleDefault, "familiarité : défaut d'un rôle tenu", errors);
            AttributeScale.Check(RelatedRoleDefault, "familiarité : défaut d'un rôle voisin", errors);
            AttributeScale.Check(OtherRoleDefault, "familiarité : défaut d'un autre rôle", errors);
            if (RelatedRoles == null)
            {
                errors.Add("familiarité : liste des rôles voisins manquante");
                return;
            }

            var seen = new HashSet<PlayerRole>();
            foreach (var role in RelatedRoles)
            {
                if (!RatingModel.IsPosition(role)) errors.Add("familiarité : rôle voisin invalide (rôle de position attendu)");
                else if (!seen.Add(role)) errors.Add("familiarité : rôle voisin " + role + " en double");
            }
        }
    }

    /// <summary>
    /// Règles du budget d'attributs (AttributeBudget) : écart maximal d'un attribut au niveau, marge de l'attribut clé sous
    /// le niveau, inclinaison du profil type vers les attributs les plus pondérés.
    /// </summary>
    public sealed class ProfileRules
    {
        /// <summary>Écart maximal d'un attribut au niveau : au-dessus pour tous, en dessous pour un attribut pondéré.</summary>
        public double MaxSpread { get; set; }

        /// <summary>Marge de l'attribut clé sous le niveau, dans [0, MaxSpread].</summary>
        public double KeyAttributeMaxBelow { get; set; }

        /// <summary>Inclinaison du profil type : un attribut de poids double de la moyenne monte de cette valeur.</summary>
        public double TypicalTilt { get; set; }

        internal void Validate(List<string> errors)
        {
            if (!(MaxSpread > 0 && MaxSpread <= AttributeScale.Max - AttributeScale.Min)) errors.Add("profil : écart maximal hors de ]0, 19]");
            if (!(KeyAttributeMaxBelow >= 0 && KeyAttributeMaxBelow <= MaxSpread)) errors.Add("profil : marge de l'attribut clé hors de [0, écart maximal]");
            if (!(TypicalTilt >= 0) || double.IsInfinity(TypicalTilt)) errors.Add("profil : inclinaison du profil type négative ou invalide");
        }
    }

    /// <summary>Contrôles communs des vecteurs de poids (rôle ou couche IGL).</summary>
    internal static class WeightChecks
    {
        /// <summary>Tolérance numérique de la somme des poids (comme ModeAProfile pour ses parts) ; pas un paramètre de jeu.</summary>
        private const double WeightSumTolerance = 1e-9;

        /// <summary>
        /// Les neuf attributs, chacun une fois, de poids fini et positif ou nul, de somme 1 à la tolérance près. Renvoie
        /// les poids lus, rangés dans l'ordre de l'énumération (0 pour un attribut absent ou invalide).
        /// </summary>
        public static double[] Validate(List<AttributeWeight> weights, string label, List<string> errors)
        {
            var result = new double[LevelAttributes.Count];
            var seen = new bool[LevelAttributes.Count];
            double sum = 0;
            foreach (var weight in weights ?? new List<AttributeWeight>())
            {
                if (weight == null)
                {
                    errors.Add(label + " : poids vide");
                    continue;
                }

                if (!LevelAttributes.IsDefined(weight.Attribute))
                {
                    errors.Add(label + " : attribut manquant ou Unknown");
                    continue;
                }

                int index = LevelAttributes.Index(weight.Attribute);
                if (seen[index])
                {
                    errors.Add(label + " : attribut " + weight.Attribute + " en double");
                    continue;
                }

                seen[index] = true;
                if (!(weight.Weight >= 0) || double.IsInfinity(weight.Weight))
                {
                    errors.Add(label + " : poids de " + weight.Attribute + " négatif ou invalide");
                    continue;
                }

                result[index] = weight.Weight;
                sum += weight.Weight;
            }

            for (int i = 0; i < seen.Length; i++)
            {
                if (!seen[i]) errors.Add(label + " : attribut " + LevelAttributes.All[i] + " manquant");
            }

            if (!(Math.Abs(sum - 1.0) <= WeightSumTolerance)) errors.Add(label + " : les poids ne font pas 1");
            return result;
        }

        /// <summary>Attribut clé défini et de poids positif dans son vecteur.</summary>
        public static void ValidateKey(LevelAttribute key, double[] weights, string label, List<string> errors)
        {
            if (!LevelAttributes.IsDefined(key)) errors.Add(label + " : attribut clé manquant ou Unknown");
            else if (!(weights[LevelAttributes.Index(key)] > 0)) errors.Add(label + " : attribut clé sans poids");
        }
    }
}
