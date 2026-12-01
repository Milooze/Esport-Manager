using System;
using System.Collections.Generic;
using System.Reflection;
using EM.Sim.Core.Common;
using Newtonsoft.Json.Linq;

namespace EM.Data.Json
{
    /// <summary>
    /// Champs qui doivent figurer dans un fichier, vérifiés sur l'arbre JSON avant la désérialisation (ADR-034) : tout
    /// nombre, booléen, date ou énumération non nullable, sauf [MayBeOmitted] ; tout champ marqué [MustBeWritten], null
    /// compris. Un champ oublié prendrait sinon sa valeur par défaut sans bruit, comme le statut de provenance avant
    /// l'ADR-032.
    /// </summary>
    public static class FieldPresence
    {
        private static readonly Dictionary<Type, PropertyInfo[]> Properties = new Dictionary<Type, PropertyInfo[]>();
        private static readonly object Lock = new object();

        /// <summary>Chemins des champs manquants (ex. « snapshots[0].dna.inCrisis »), dans l'ordre du type.</summary>
        public static List<string> Missing(JToken json, Type type)
        {
            var missing = new List<string>();
            Check(json, type, string.Empty, missing);
            return missing;
        }

        private static void Check(JToken token, Type type, string path, List<string> missing)
        {
            type = Nullable.GetUnderlyingType(type) ?? type;
            if (token is JObject obj)
            {
                if (!IsDataClass(type)) return;
                foreach (var property in DataProperties(type))
                {
                    string name = CamelCase(property.Name);
                    string childPath = path.Length == 0 ? name : path + "." + name;
                    JToken value = Find(obj, name);
                    if (value == null)
                    {
                        if (MustBePresent(property)) missing.Add(childPath);
                        continue;
                    }

                    string typeError = TypeError(value, property.PropertyType);
                    if (typeError != null)
                    {
                        missing.Add(childPath + " (" + typeError + ")");
                        continue;
                    }

                    Check(value, property.PropertyType, childPath, missing);
                }
            }
            else if (token is JArray array)
            {
                Type element = ElementType(type);
                if (element == null) return;
                for (int i = 0; i < array.Count; i++) Check(array[i], element, path + "[" + i + "]", missing);
            }
        }

        /// <summary>
        /// Jeton incompatible avec le type de la propriété, ou null : un entier (int, long, short) exige un jeton entier,
        /// un double un nombre, un booléen un booléen, une liste ou un tableau n'est jamais écrit null (un décimal ne
        /// s'arrondit pas en silence, une liste null ne se remplace pas par une liste vide).
        /// </summary>
        private static string TypeError(JToken token, Type propertyType)
        {
            Type type = Nullable.GetUnderlyingType(propertyType) ?? propertyType;
            if (token.Type == JTokenType.Null)
            {
                if (ElementType(type) != null) return "liste écrite null";
                if (propertyType.IsValueType && Nullable.GetUnderlyingType(propertyType) == null) return "null non admis";
                return null;
            }

            if (type == typeof(int) || type == typeof(long) || type == typeof(short))
            {
                return token.Type == JTokenType.Integer ? null : "entier attendu, lu " + token.Type;
            }

            if (type == typeof(double) || type == typeof(float) || type == typeof(decimal))
            {
                return token.Type == JTokenType.Integer || token.Type == JTokenType.Float ? null : "nombre attendu, lu " + token.Type;
            }

            if (type == typeof(bool)) return token.Type == JTokenType.Boolean ? null : "booléen attendu, lu " + token.Type;
            return null;
        }

        private static bool MustBePresent(PropertyInfo property)
        {
            if (property.IsDefined(typeof(MustBeWrittenAttribute), true)) return true;
            if (property.IsDefined(typeof(MayBeOmittedAttribute), true)) return false;
            Type type = property.PropertyType;
            return type.IsValueType && Nullable.GetUnderlyingType(type) == null;
        }

        /// <summary>Classes de données du projet ; les types du framework (chaînes, listes) ne se parcourent pas champ à champ.</summary>
        private static bool IsDataClass(Type type) =>
            type.IsClass && type != typeof(string) && type.Namespace != null && type.Namespace.StartsWith("EM.", StringComparison.Ordinal);

        /// <summary>Propriétés publiques que la désérialisation renseigne (setter public, sans index).</summary>
        private static PropertyInfo[] DataProperties(Type type)
        {
            lock (Lock)
            {
                if (Properties.TryGetValue(type, out var cached)) return cached;
                var result = new List<PropertyInfo>();
                foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
                {
                    if (property.GetIndexParameters().Length == 0 && property.GetSetMethod() != null) result.Add(property);
                }

                cached = result.ToArray();
                Properties[type] = cached;
                return cached;
            }
        }

        /// <summary>Comme Newtonsoft : le nom exact d'abord, puis sans tenir compte de la casse.</summary>
        private static JToken Find(JObject obj, string name)
        {
            JToken exact = obj[name];
            if (exact != null) return exact;
            foreach (var property in obj.Properties())
            {
                if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase)) return property.Value;
            }

            return null;
        }

        private static Type ElementType(Type type)
        {
            if (type.IsArray) return type.GetElementType();
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>)) return type.GetGenericArguments()[0];
            return null;
        }

        private static string CamelCase(string name) => name.Length == 0 ? name : char.ToLowerInvariant(name[0]) + name.Substring(1);
    }
}
