using System;
using System.Collections.Generic;
using EM.Sim.Core.Common;

namespace EM.Sim.Core.Ratings
{
    /// <summary>
    /// Budget d'attributs (ADR-042) : un niveau cible se répartit en attributs. Bornes, avec R le niveau, D l'écart
    /// maximal et M la marge de l'attribut clé : un attribut pondéré reste dans [max(1, R − D), min(20, R + D)], un
    /// attribut de poids nul dans [1, min(20, R + D)], et l'attribut clé de la clé de rôle ne descend pas sous R − M.
    /// Un profil ajusté n'est donc jamais un profil impossible, quels que soient les poids du modèle. Le même profil type
    /// (<see cref="Typical"/>) sert au générateur (avec un bruit seedé, phase 5) et à l'estimation d'un joueur réel (sans
    /// bruit). Déterministe : aucun tirage ici.
    /// </summary>
    public sealed class AttributeBudget
    {
        /// <summary>
        /// Tolérance numérique de CheckProfile : un profil ajusté par Fit touche ses bornes à l'arrondi près ; pas un
        /// paramètre de jeu.
        /// </summary>
        private const double BoundTolerance = 1e-9;

        private readonly RatingCalculator _calculator;

        public AttributeBudget(RatingCalculator calculator)
        {
            _calculator = calculator ?? throw new ArgumentNullException(nameof(calculator));
        }

        /// <summary>
        /// Ajuste un profil brut pour qu'il atteigne exactement le niveau cible : chaque attribut est borné, puis les
        /// attributs pondérés libres (ceux qui ne butent pas dans le sens de l'écart) reçoivent le même décalage, écart
        /// divisé par la somme de leurs poids, et sont rebornés ; on recommence tant qu'une borne a coupé le décalage, au
        /// plus (nombre d'attributs pondérés + 1) fois. Les attributs de poids nul ne sont que bornés. L'attribut clé a pour
        /// plancher R − marge (au moins le plancher des attributs pondérés) : la cible reste atteignable, puisque chaque
        /// plancher est sous R et chaque plafond au-dessus. Le profil brut n'est pas modifié.
        /// </summary>
        public AttributeVector Fit(AttributeVector raw, RoleKey key, double target)
        {
            if (raw == null) throw new ArgumentNullException(nameof(raw));
            CheckTarget(target, nameof(target));
            double[] weights = _calculator.ResolvedWeights(key);
            int count = weights.Length;
            var lower = new double[count];
            var upper = new double[count];
            Bounds(weights, LevelAttributes.Index(_calculator.KeyAttribute(key)), target, lower, upper);

            var fitted = raw.Clone();
            int weighted = 0;
            for (int i = 0; i < count; i++)
            {
                double value = fitted.At(i);
                if (double.IsNaN(value) || double.IsInfinity(value))
                {
                    throw new ArgumentException("Profil brut : " + LevelAttributes.All[i] + " n'est pas un nombre fini.", nameof(raw));
                }

                fitted.SetAt(i, Clamp(value, lower[i], upper[i]));
                if (weights[i] > 0) weighted++;
            }

            // Le signe de l'écart ne change pas d'un tour à l'autre (une borne ne fait que retenir le décalage), et chaque
            // tour atteint la cible ou fige au moins un attribut : weighted + 1 tours suffisent (borne structurelle).
            for (int round = 0; round <= weighted; round++)
            {
                double gap = target - _calculator.Level(fitted, key);
                if (gap == 0) break;
                bool up = gap > 0;
                double free = 0;
                for (int i = 0; i < count; i++)
                {
                    if (IsFree(weights[i], fitted.At(i), lower[i], upper[i], up)) free += weights[i];
                }

                if (free == 0) break;
                double shift = gap / free;
                bool cut = false;
                for (int i = 0; i < count; i++)
                {
                    if (!IsFree(weights[i], fitted.At(i), lower[i], upper[i], up)) continue;
                    double moved = fitted.At(i) + shift;
                    double bounded = Clamp(moved, lower[i], upper[i]);
                    if (bounded != moved) cut = true;
                    fitted.SetAt(i, bounded);
                }

                if (!cut) break;
            }

            return fitted;
        }

        /// <summary>
        /// Profil type d'une clé à un niveau : chaque attribut pondéré part de R + inclinaison × (w / w̄ − 1), où w̄ est la
        /// moyenne des poids non nuls ; un attribut de poids nul part de R − inclinaison ; puis <see cref="Fit"/>, qui
        /// garde l'attribut clé au-dessus de R − marge.
        /// </summary>
        public AttributeVector Typical(RoleKey key, double level)
        {
            CheckTarget(level, nameof(level));
            double[] weights = _calculator.ResolvedWeights(key);
            double tilt = _calculator.TypicalTilt;
            double total = 0;
            int weighted = 0;
            foreach (double weight in weights)
            {
                if (weight > 0)
                {
                    total += weight;
                    weighted++;
                }
            }

            double mean = total / weighted;
            var raw = new AttributeVector();
            for (int i = 0; i < weights.Length; i++)
            {
                raw.SetAt(i, weights[i] > 0 ? level + (tilt * ((weights[i] / mean) - 1)) : level - tilt);
            }

            return Fit(raw, key, level);
        }

        /// <summary>
        /// Profil impossible pour une clé, avec R son niveau : attribut au-dessus de R + écart maximal, attribut pondéré
        /// sous R − écart maximal, attribut clé (celui de la couche pour un IGL) sous R − marge, ou attribut hors de
        /// l'échelle. Les messages ne citent que des noms d'attributs, jamais une valeur : ils peuvent aller dans
        /// PackIssues pour un complément sans révéler de valeur privée (ADR-040).
        /// </summary>
        public List<string> CheckProfile(AttributeVector attributes, RoleKey key)
        {
            if (attributes == null) throw new ArgumentNullException(nameof(attributes));
            double[] weights = _calculator.ResolvedWeights(key);
            var problems = new List<string>();
            for (int i = 0; i < weights.Length; i++)
            {
                double value = attributes.At(i);
                if (!(value >= AttributeScale.Min && value <= AttributeScale.Max)) problems.Add(LevelAttributes.All[i] + " hors de l'échelle");
            }

            if (problems.Count > 0) return problems;

            double level = _calculator.Level(attributes, key);
            double spread = _calculator.MaxSpread;
            for (int i = 0; i < weights.Length; i++)
            {
                double value = attributes.At(i);
                if (value > level + spread + BoundTolerance) problems.Add(LevelAttributes.All[i] + " au-dessus de l'écart maximal");
                if (weights[i] > 0 && value < level - spread - BoundTolerance) problems.Add(LevelAttributes.All[i] + " pondéré sous l'écart maximal");
            }

            var keyAttribute = _calculator.KeyAttribute(key);
            if (attributes[keyAttribute] < level - _calculator.KeyAttributeMaxBelow - BoundTolerance) problems.Add("attribut clé " + keyAttribute + " trop bas");
            return problems;
        }

        private void Bounds(double[] weights, int keyIndex, double level, double[] lower, double[] upper)
        {
            double spread = _calculator.MaxSpread;
            double top = Math.Min(AttributeScale.Max, level + spread);
            double bottom = Math.Max(AttributeScale.Min, level - spread);
            for (int i = 0; i < weights.Length; i++)
            {
                lower[i] = weights[i] > 0 ? bottom : AttributeScale.Min;
                upper[i] = top;
            }

            // L'attribut clé est toujours pondéré (Validate) ; sa marge est dans [0, écart maximal], donc R − marge est dans
            // [R − D, R] et sous le plafond.
            lower[keyIndex] = Math.Max(lower[keyIndex], level - _calculator.KeyAttributeMaxBelow);
        }

        private static bool IsFree(double weight, double value, double lower, double upper, bool up) =>
            weight > 0 && (up ? value < upper : value > lower);

        private static double Clamp(double value, double lower, double upper) => Math.Max(lower, Math.Min(upper, value));

        private static void CheckTarget(double level, string name)
        {
            if (!(level >= AttributeScale.Min && level <= AttributeScale.Max))
            {
                throw new ArgumentOutOfRangeException(name, level, "Niveau hors de l'échelle [1, 20].");
            }
        }
    }
}
