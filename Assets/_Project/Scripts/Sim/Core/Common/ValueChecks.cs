using System.Collections.Generic;

namespace EM.Sim.Core.Common
{
    /// <summary>
    /// Échelle des attributs (WORLD_MODEL §1) : entiers absolus de 1 à 20, comparables d'une époque à l'autre.
    /// Ce sont des conventions du schéma, pas des paramètres de jeu.
    /// </summary>
    public static class AttributeScale
    {
        public const int Min = 1;
        public const int Max = 20;

        /// <summary>Valeur moyenne, et valeur d'un trait de caractère non documenté d'une personne réelle.</summary>
        public const int Neutral = 10;

        /// <summary>
        /// Attribut décimal de 1 à 20 : la progression avance par petits pas, que des entiers effaceraient ; les fichiers
        /// peuvent écrire des entiers, l'interface arrondit (ADR-034).
        /// </summary>
        public static void Check(double value, string label, List<string> errors)
        {
            // Écrit ainsi pour refuser aussi NaN.
            if (!(value >= Min && value <= Max)) errors.Add(label + " hors de [1, 20] : " + value.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        /// <summary>Niveau décimal sur la même échelle (frontière de niveau, niveau moyen d'un palier).</summary>
        public static void CheckLevel(double value, string label, List<string> errors)
        {
            // Écrit ainsi pour refuser aussi NaN.
            if (!(value >= Min && value <= Max)) errors.Add(label + " hors de [1, 20]");
        }
    }

    /// <summary>Contrôles de valeurs partagés par les Validate().</summary>
    public static class ValueChecks
    {
        /// <summary>Ratio ou probabilité dans [0, 1] ; NaN refusé.</summary>
        public static void Unit(double value, string label, List<string> errors)
        {
            if (!(value >= 0 && value <= 1)) errors.Add(label + " hors de [0, 1]");
        }

        public static void NonNegative(long value, string label, List<string> errors)
        {
            if (value < 0) errors.Add(label + " négatif");
        }

        /// <summary>Nombre fini et positif ou nul ; NaN et infini refusés.</summary>
        public static void NonNegative(double value, string label, List<string> errors)
        {
            if (!(value >= 0) || double.IsInfinity(value)) errors.Add(label + " négatif ou invalide");
        }

        /// <summary>Ajoute le message si la chaîne est absente ou vide.</summary>
        public static void Required(string value, string message, List<string> errors)
        {
            if (string.IsNullOrWhiteSpace(value)) errors.Add(message);
        }
    }

    /// <summary>Identifiants des fichiers : kebab-case ASCII (lettres minuscules, chiffres, tirets simples).</summary>
    public static class DataIds
    {
        public static bool IsValid(string id)
        {
            if (string.IsNullOrEmpty(id) || id[0] == '-' || id[id.Length - 1] == '-') return false;
            for (int i = 0; i < id.Length; i++)
            {
                char c = id[i];
                bool allowed = (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '-';
                if (!allowed || (c == '-' && id[i - 1] == '-')) return false;
            }

            return true;
        }
    }

    /// <summary>Codes ISO 3166-1 alpha-2 (pays) et ISO 639-1 (langues), en minuscules : deux lettres.</summary>
    public static class IsoCodes
    {
        public static bool IsTwoLetterCode(string code) =>
            code != null && code.Length == 2 && code[0] >= 'a' && code[0] <= 'z' && code[1] >= 'a' && code[1] <= 'z';

        /// <summary>Liste de codes : au moins un si demandé, chacun de deux lettres minuscules, sans doublon.</summary>
        public static void CheckList(List<string> codes, string label, bool required, List<string> errors)
        {
            if (codes == null || codes.Count == 0)
            {
                if (required) errors.Add(label + " : aucun code");
                return;
            }

            var seen = new HashSet<string>();
            foreach (var code in codes)
            {
                if (!IsTwoLetterCode(code)) errors.Add(label + " : code invalide « " + code + " » (deux lettres minuscules)");
                else if (!seen.Add(code)) errors.Add(label + " : code en double « " + code + " »");
            }
        }
    }
}
