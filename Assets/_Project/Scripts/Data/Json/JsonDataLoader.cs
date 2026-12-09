using System;
using System.Collections.Generic;
using System.IO;
using EM.Sim.Core.Common;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;

namespace EM.Data.Json
{
    /// <summary>
    /// Lecture stricte des fichiers JSON de Data/ et des packs. Le texte est d'abord lu en arbre (clé en double refusée,
    /// aucune chaîne transformée en date), la version du schéma est vérifiée, puis l'arbre devient l'objet attendu : un
    /// champ inconnu est une erreur, pas un oubli silencieux.
    /// </summary>
    public static class JsonDataLoader
    {
        private static readonly JsonSerializer Serializer = JsonSerializer.Create(CreateSettings());

        private static readonly JsonLoadSettings LoadSettings = new JsonLoadSettings
        {
            DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error,
        };

        public static T LoadFile<T>(string path)
        {
            if (!File.Exists(path)) throw new FileNotFoundException("Fichier de données introuvable", path);
            JObject json = ParseObject(File.ReadAllText(path), path);
            int version = ReadSchemaVersion(json, path);
            if (version != DataSchema.CurrentVersion)
            {
                throw new InvalidDataException(
                    "Schéma version " + version + " dans " + path + " : version attendue " + DataSchema.CurrentVersion +
                    ". Mettre les données à jour avec « dotnet run --project Tools/migrations ».");
            }

            var missing = FieldPresence.Missing(json, typeof(T));
            if (missing.Count > 0)
            {
                throw new InvalidDataException("Champ(s) non écrit(s) dans " + path + " : " + string.Join(", ", missing) +
                    ". Un nombre, un booléen, une date ou une énumération s'écrit toujours, comme un champ dont null a un sens.");
            }

            T value;
            try
            {
                value = json.ToObject<T>(Serializer);
            }
            catch (JsonException e)
            {
                throw new InvalidDataException("JSON invalide dans " + path + " : " + e.Message, e);
            }

            if (value == null) throw new InvalidDataException("Fichier vide : " + path);
            return value;
        }

        /// <summary>Charge tous les .json d'un dossier, dans l'ordre alphabétique (déterministe).</summary>
        public static List<T> LoadDirectory<T>(string directory)
        {
            var result = new List<T>();
            foreach (var file in LoadDirectoryWithPaths<T>(directory)) result.Add(file.Value);
            return result;
        }

        /// <summary>Comme LoadDirectory, avec le chemin de chaque fichier (pour vérifier que son nom est l'identifiant).</summary>
        public static List<LoadedFile<T>> LoadDirectoryWithPaths<T>(string directory)
        {
            var result = new List<LoadedFile<T>>();
            foreach (var file in JsonFiles(directory)) result.Add(new LoadedFile<T>(file, LoadFile<T>(file)));
            return result;
        }

        /// <summary>Fichiers .json d'un dossier (sans ses sous-dossiers), triés par nom (ordinal) ; vide si le dossier manque.</summary>
        public static string[] JsonFiles(string directory)
        {
            if (!Directory.Exists(directory)) return new string[0];
            var files = Directory.GetFiles(directory, "*.json", SearchOption.TopDirectoryOnly);
            Array.Sort(files, StringComparer.Ordinal);
            return files;
        }

        /// <summary>
        /// Arbre d'un texte JSON qui doit être un seul objet. Lève InvalidDataException pour un JSON invalide, une clé en
        /// double, une racine qui n'est pas un objet ou du contenu après l'objet.
        /// </summary>
        public static JObject ParseObject(string text, string path)
        {
            try
            {
                using (var reader = new JsonTextReader(new StringReader(text)) { DateParseHandling = DateParseHandling.None })
                {
                    JToken token = JToken.ReadFrom(reader, LoadSettings);
                    while (reader.Read())
                    {
                        if (reader.TokenType != JsonToken.Comment) throw new InvalidDataException("Contenu après l'objet JSON dans " + path);
                    }

                    if (token.Type != JTokenType.Object) throw new InvalidDataException("Objet JSON attendu dans " + path);
                    RejectCaseDuplicates(token, path);
                    return (JObject)token;
                }
            }
            catch (JsonException e)
            {
                throw new InvalidDataException("JSON invalide dans " + path + " : " + e.Message, e);
            }
        }

        /// <summary>Deux clés d'un même objet égales à la casse près désignent le même champ pour Newtonsoft : refusé.</summary>
        private static void RejectCaseDuplicates(JToken token, string path)
        {
            if (token is JObject obj)
            {
                var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var property in obj.Properties())
                {
                    if (!names.Add(property.Name)) throw new InvalidDataException("Clé en double (à la casse près) « " + property.Name + " » dans " + path);
                    RejectCaseDuplicates(property.Value, path);
                }
            }
            else if (token is JArray array)
            {
                foreach (var item in array) RejectCaseDuplicates(item, path);
            }
        }

        /// <summary>Version du schéma d'un fichier : 0 si le champ manque (fichiers d'avant la version 1).</summary>
        public static int ReadSchemaVersion(JObject json, string path)
        {
            JToken token = json["schemaVersion"];
            if (token == null) return 0;
            if (token.Type != JTokenType.Integer) throw new InvalidDataException("schemaVersion n'est pas un entier dans " + path);
            long version;
            try
            {
                version = token.Value<long>();
            }
            catch (Exception e) when (e is OverflowException || e is InvalidCastException)
            {
                throw new InvalidDataException("schemaVersion hors limites dans " + path);
            }

            if (version < 0 || version > int.MaxValue) throw new InvalidDataException("schemaVersion hors limites dans " + path);
            return (int)version;
        }

        private static JsonSerializerSettings CreateSettings()
        {
            var settings = new JsonSerializerSettings
            {
                MissingMemberHandling = MissingMemberHandling.Error,
                DateParseHandling = DateParseHandling.None,
                DateTimeZoneHandling = DateTimeZoneHandling.Unspecified,
            };
            settings.ContractResolver = new ReadContractResolver();
            settings.Converters.Add(new StrictEnumConverter());
            settings.Converters.Add(new PartialDateConverter());
            settings.Converters.Add(new StrictDateConverter());
            return settings;
        }

        /// <summary>
        /// Même contrat que l'écrivain (DataJsonWriter) : une propriété sans setter public n'est jamais écrite, donc jamais
        /// lue. Sans cela, Newtonsoft remplit une liste ou un objet en lecture seule déjà initialisé ; avec cela, une clé
        /// qui la vise est refusée comme un champ inconnu (MissingMemberHandling.Error).
        /// </summary>
        private sealed class ReadContractResolver : Newtonsoft.Json.Serialization.DefaultContractResolver
        {
            protected override System.Collections.Generic.IList<Newtonsoft.Json.Serialization.JsonProperty> CreateProperties(Type type, MemberSerialization memberSerialization)
            {
                // Retirée du contrat (et non Ignored, que Newtonsoft saute sans erreur) : la clé devient un membre inconnu.
                var properties = base.CreateProperties(type, memberSerialization);
                var kept = new List<Newtonsoft.Json.Serialization.JsonProperty>(properties.Count);
                foreach (var property in properties)
                {
                    var info = type.GetProperty(property.UnderlyingName, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    if (info != null && info.GetSetMethod() == null && info.GetIndexParameters().Length == 0 && property.UnderlyingName == info.Name) continue;
                    kept.Add(property);
                }

                return kept;
            }
        }

        /// <summary>
        /// Une énumération s'écrit par le nom d'une seule de ses valeurs. Refusés : un numéro, qui changerait de sens
        /// quand une valeur s'insère (ProvenanceStatus.Unknown = 0 a décalé les autres statuts) ; une liste de noms
        /// (« Sourced, Estimated »), que Newtonsoft combinerait par un OU binaire en une autre valeur ; une valeur non définie.
        /// </summary>
        private sealed class StrictEnumConverter : StringEnumConverter
        {
            public StrictEnumConverter()
            {
                AllowIntegerValues = false;
            }

            public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
            {
                Type enumType = Nullable.GetUnderlyingType(objectType) ?? objectType;
                bool isFlags = enumType.IsDefined(typeof(FlagsAttribute), false);
                if (!isFlags && reader.TokenType == JsonToken.String && ((string)reader.Value).IndexOf(',') >= 0)
                {
                    throw new JsonSerializationException("Une seule valeur de " + enumType.Name + " attendue, lu « " + reader.Value + " ». Path '" + reader.Path + "'.");
                }

                if (reader.TokenType == JsonToken.String && Enum.GetName(enumType, 0) == "Unknown" && (string)reader.Value == "Unknown")
                {
                    throw new JsonSerializationException("La valeur Unknown de " + enumType.Name + " marque une valeur absente : elle ne s'écrit pas. Path '" + reader.Path + "'.");
                }

                object value = base.ReadJson(reader, objectType, existingValue, serializer);
                if (!isFlags && value != null && !Enum.IsDefined(enumType, value))
                {
                    throw new JsonSerializationException("Valeur inconnue de " + enumType.Name + " : " + value + ". Path '" + reader.Path + "'.");
                }

                return value;
            }
        }
    }

    /// <summary>Date partielle écrite « AAAA », « AAAA-MM » ou « AAAA-MM-JJ » ; tout autre texte est refusé.</summary>
    public sealed class PartialDateConverter : JsonConverter
    {
        public override bool CanConvert(Type objectType) => objectType == typeof(PartialDate) || objectType == typeof(PartialDate?);

        public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.Null)
            {
                if (objectType == typeof(PartialDate?)) return null;
                throw new JsonSerializationException("Date attendue, lu null. Path '" + reader.Path + "'.");
            }

            if (reader.TokenType == JsonToken.String && PartialDate.TryParse((string)reader.Value, out var date)) return date;
            if (reader.TokenType == JsonToken.Date) return PartialDate.FromDate((DateTime)reader.Value);
            throw new JsonSerializationException("Date attendue au format AAAA, AAAA-MM ou AAAA-MM-JJ, lu « " + reader.Value + " ». Path '" + reader.Path + "'.");
        }

        public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
        {
            if (value == null)
            {
                writer.WriteNull();
                return;
            }

            var date = (PartialDate)value;
            if (date.IsSet) writer.WriteValue(date.ToString());
            else writer.WriteNull();
        }
    }

    /// <summary>
    /// Date de calendrier écrite « AAAA-MM-JJ » exactement (ni heure, ni fuseau, ni autre format, ni chaîne vide) ; null
    /// admis seulement pour un DateTime?. La date lue ne dépend ni de la machine ni de sa culture.
    /// </summary>
    public sealed class StrictDateConverter : JsonConverter
    {
        private static readonly System.Text.RegularExpressions.Regex Shape =
            new System.Text.RegularExpressions.Regex(@"^[0-9]{4}-[0-9]{2}-[0-9]{2}\z", System.Text.RegularExpressions.RegexOptions.CultureInvariant);

        public override bool CanConvert(Type objectType) => objectType == typeof(DateTime) || objectType == typeof(DateTime?);

        public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.Null)
            {
                if (objectType == typeof(DateTime?)) return null;
                throw new JsonSerializationException("Date attendue, lu null. Path '" + reader.Path + "'.");
            }

            if (reader.TokenType == JsonToken.String)
            {
                string text = (string)reader.Value;
                if (Shape.IsMatch(text) && DateTime.TryParseExact(text, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var date))
                {
                    return DateTime.SpecifyKind(date, DateTimeKind.Unspecified);
                }
            }

            throw new JsonSerializationException("Date attendue au format AAAA-MM-JJ, lu « " + reader.Value + " ». Path '" + reader.Path + "'.");
        }

        public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
        {
            if (value == null)
            {
                writer.WriteNull();
                return;
            }

            writer.WriteValue(((DateTime)value).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture));
        }
    }

    /// <summary>Entité lue et le fichier d'où elle vient.</summary>
    public readonly struct LoadedFile<T>
    {
        public LoadedFile(string path, T value)
        {
            Path = path;
            Value = value;
        }

        public string Path { get; }
        public T Value { get; }
    }

    /// <summary>Version courante du schéma des données (ADR-034) ; chaque fichier l'écrit dans « schemaVersion ».</summary>
    public static class DataSchema
    {
        public const int CurrentVersion = 1;
    }
}
