using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Collections.Generic;
using EM.Sim.Core.Careers;
using EM.Sim.Core.Common;
using EM.Sim.Core.Competition;
using EM.Sim.Core.Organizations;
using EM.Sim.Core.People;
using EM.Sim.Core.Ratings;
using EM.Sim.Core.World;
using EM.Sim.Games.CounterStrike.Economy;
using EM.Sim.Games.CounterStrike.Meta;
using EM.Sim.Games.CounterStrike.Rules;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;

namespace EM.Data.Json
{
    /// <summary>
    /// Écrit les fichiers de données dans le style de Data/ : UTF-8 sans BOM, indentation de 2 espaces, fins de ligne LF,
    /// noms de champs en camelCase, énumérations par leur nom, dates AAAA-MM-JJ, champs nuls omis. Les listes courtes de
    /// valeurs simples tiennent sur une ligne, comme les petits objets plats d'une liste.
    /// Sert à la migration et à l'export des entités créées en jeu (pack personnel).
    /// </summary>
    public static class DataJsonWriter
    {
        /// <summary>Au-delà, une liste ou un objet plat passe sur plusieurs lignes.</summary>
        private const int MaxInlineWidth = 100;

        private const string Indent = "  ";

        private static readonly JsonSerializer Serializer = JsonSerializer.Create(new JsonSerializerSettings
        {
            ContractResolver = new DataContractResolver(),
            NullValueHandling = NullValueHandling.Ignore,
            Converters = { new StringEnumConverter(), new PartialDateConverter() },
        });

        /// <summary>Texte JSON d'une entité, terminé par une fin de ligne. Refusé pour une entité qui a reçu un complément de pack (ADR-040).</summary>
        public static string Serialize(object entity)
        {
            if (entity == null) throw new ArgumentNullException(nameof(entity));
            if (ComplementGuard.IsComplemented(entity))
            {
                throw new InvalidOperationException("Entité complétée par un pack de UserData/ (blocs privés) : elle ne s'écrit pas, Data/ est public (ADR-040).");
            }

            return Format(JToken.FromObject(entity, Serializer));
        }

        /// <summary>Dossier de Data/ de chaque type d'entité, par type exact (ADR-040) ; un type absent ne s'écrit pas par WriteEntity.</summary>
        private static readonly Dictionary<Type, string> DataFolders = new Dictionary<Type, string>
        {
            { typeof(Player), "players" },
            { typeof(StaffMember), "staff" },
            { typeof(Organization), "teams" },
            { typeof(Tournament), "tournaments" },
            { typeof(CsRuleset), "eras/rulesets" },
            { typeof(EcosystemDefinition), "world/ecosystems" },
            { typeof(ModeAProfile), "world/careers" },
            { typeof(BuyPolicy), "eras/buy-policies" },
            { typeof(WorldParams), "world/params" },
            { typeof(RatingModel), "world/rating-models" },
            { typeof(DataState), "world/data-state" },
            { typeof(ImportMap), "world/import-maps" },
            { typeof(TacticalTechnology), "eras/tech" },
        };

        /// <summary>
        /// Écrit une entité dans Data/ : le chemin se déduit du type et de l'identifiant, et tout contrôle du chargeur
        /// (CheckEntity : identifiant, Validate, origine admise, rien de privé pour une entité réelle) s'applique avant
        /// l'écriture ; une entité refusée n'écrit rien. Renvoie le chemin écrit (ADR-040, défense en profondeur : le rempart
        /// reste Tools/validators sans pack).
        /// </summary>
        public static string WriteEntity(string projectRoot, IDataEntity entity)
        {
            if (projectRoot == null) throw new ArgumentNullException(nameof(projectRoot));
            if (entity == null) throw new ArgumentNullException(nameof(entity));
            if (!DataFolders.TryGetValue(entity.GetType(), out string folder))
            {
                throw new ArgumentException("Type d'entité sans dossier dans Data/ : " + entity.GetType().Name, nameof(entity));
            }

            if (!DataIds.IsValid(entity.Id)) throw new InvalidDataException("Écriture refusée dans Data/ pour " + entity.GetType().Name + " : identifiant invalide (kebab-case ASCII attendu).");
            string path = Path.Combine(ProjectPaths.DataDirectory(projectRoot), folder.Replace('/', Path.DirectorySeparatorChar), entity.Id + ".json");
            var errors = GameDataCatalog.CheckEntity(path, entity, null);
            if (errors.Count > 0)
            {
                throw new InvalidDataException("Écriture refusée dans Data/ pour " + entity.GetType().Name + " " + entity.Id + " : " + string.Join(" ; ", errors));
            }

            string json = Serialize(entity);
            WriteFile(path, json);
            return path;
        }

        /// <summary>Texte JSON d'un arbre déjà construit, terminé par une fin de ligne.</summary>
        public static string Format(JToken token)
        {
            if (token == null) throw new ArgumentNullException(nameof(token));
            var builder = new StringBuilder();
            Write(token, builder, 0);
            builder.Append('\n');
            return builder.ToString();
        }

        /// <summary>Écrit le texte en UTF-8 sans BOM, en créant le dossier au besoin.</summary>
        public static void WriteFile(string path, string json)
        {
            string directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            File.WriteAllText(path, json, new UTF8Encoding(false));
        }

        private static void Write(JToken token, StringBuilder builder, int depth)
        {
            switch (token.Type)
            {
                case JTokenType.Object:
                    WriteObject((JObject)token, builder, depth);
                    break;
                case JTokenType.Array:
                    WriteArray((JArray)token, builder, depth);
                    break;
                default:
                    builder.Append(Primitive(token));
                    break;
            }
        }

        private static void WriteObject(JObject obj, StringBuilder builder, int depth)
        {
            if (!obj.HasValues)
            {
                builder.Append("{}");
                return;
            }

            builder.Append("{\n");
            int index = 0;
            foreach (var property in obj.Properties())
            {
                AppendIndent(builder, depth + 1);
                builder.Append(JsonConvert.ToString(property.Name)).Append(": ");
                Write(property.Value, builder, depth + 1);
                if (++index < obj.Count) builder.Append(',');
                builder.Append('\n');
            }

            AppendIndent(builder, depth);
            builder.Append('}');
        }

        private static void WriteArray(JArray array, StringBuilder builder, int depth)
        {
            if (array.Count == 0)
            {
                builder.Append("[]");
                return;
            }

            string inline = InlineArray(array);
            if (inline != null && inline.Length + (depth + 1) * Indent.Length <= MaxInlineWidth)
            {
                builder.Append(inline);
                return;
            }

            builder.Append("[\n");
            for (int i = 0; i < array.Count; i++)
            {
                AppendIndent(builder, depth + 1);
                string flat = array[i] is JObject obj ? InlineObject(obj) : null;
                if (flat != null && flat.Length + (depth + 1) * Indent.Length <= MaxInlineWidth) builder.Append(flat);
                else Write(array[i], builder, depth + 1);
                if (i < array.Count - 1) builder.Append(',');
                builder.Append('\n');
            }

            AppendIndent(builder, depth);
            builder.Append(']');
        }

        /// <summary>« [a, b, c] » si tous les éléments sont des valeurs simples ; null sinon.</summary>
        private static string InlineArray(JArray array)
        {
            var builder = new StringBuilder("[");
            for (int i = 0; i < array.Count; i++)
            {
                if (array[i] is JContainer) return null;
                if (i > 0) builder.Append(", ");
                builder.Append(Primitive(array[i]));
            }

            return builder.Append(']').ToString();
        }

        /// <summary>« { "a": 1, "b": "x" } » si toutes les valeurs de l'objet sont simples ; null sinon.</summary>
        private static string InlineObject(JObject obj)
        {
            if (!obj.HasValues) return "{}";
            var builder = new StringBuilder("{ ");
            int index = 0;
            foreach (var property in obj.Properties())
            {
                if (property.Value is JContainer) return null;
                if (index++ > 0) builder.Append(", ");
                builder.Append(JsonConvert.ToString(property.Name)).Append(": ").Append(Primitive(property.Value));
            }

            return builder.Append(" }").ToString();
        }

        private static string Primitive(JToken token)
        {
            if (token.Type == JTokenType.Date)
            {
                var date = (DateTime)((JValue)token).Value;
                return JsonConvert.ToString(date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            }

            return token.ToString(Formatting.None);
        }

        private static void AppendIndent(StringBuilder builder, int depth)
        {
            for (int i = 0; i < depth; i++) builder.Append(Indent);
        }

        /// <summary>
        /// camelCase ; propriétés calculées (sans setter public) jamais écrites ; champs [MustBeWritten] écrits même nuls,
        /// pour que le fichier se relise (FieldPresence).
        /// </summary>
        private sealed class DataContractResolver : CamelCasePropertyNamesContractResolver
        {
            private static void RefuseComplemented(object value, System.Runtime.Serialization.StreamingContext context)
            {
                if (ComplementGuard.IsComplemented(value))
                {
                    throw new InvalidOperationException("Entité complétée par un pack de UserData/ (blocs privés) : elle ne s'écrit pas, Data/ est public (ADR-040).");
                }
            }

            /// <summary>La garde vaut à chaque niveau : une liste d'entités ou une entité imbriquée passe aussi par ici.</summary>
            protected override JsonObjectContract CreateObjectContract(Type objectType)
            {
                var contract = base.CreateObjectContract(objectType);
                if (objectType == typeof(Player) || objectType == typeof(StaffMember) || objectType == typeof(Organization))
                {
                    contract.OnSerializingCallbacks.Add(RefuseComplemented);
                }

                return contract;
            }

            protected override JsonProperty CreateProperty(MemberInfo member, MemberSerialization memberSerialization)
            {
                var property = base.CreateProperty(member, memberSerialization);
                if (member is PropertyInfo info && info.GetSetMethod() == null) property.Ignored = true;
                if (member.IsDefined(typeof(MustBeWrittenAttribute), true)) property.NullValueHandling = NullValueHandling.Include;
                return property;
            }
        }
    }
}
