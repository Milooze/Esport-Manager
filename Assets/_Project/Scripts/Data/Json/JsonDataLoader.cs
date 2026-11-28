using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace EM.Data.Json
{
    /// <summary>Lecture stricte des fichiers JSON de Data/ : un champ inconnu est une erreur, pas un oubli silencieux.</summary>
    public static class JsonDataLoader
    {
        private static readonly JsonSerializerSettings Settings = CreateSettings();

        public static T LoadFile<T>(string path)
        {
            if (!File.Exists(path)) throw new FileNotFoundException("Fichier de données introuvable", path);
            T value;
            try
            {
                value = JsonConvert.DeserializeObject<T>(File.ReadAllText(path), Settings);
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
            if (!Directory.Exists(directory)) return result;
            var files = Directory.GetFiles(directory, "*.json", SearchOption.TopDirectoryOnly);
            Array.Sort(files, StringComparer.Ordinal);
            foreach (var file in files) result.Add(LoadFile<T>(file));
            return result;
        }

        private static JsonSerializerSettings CreateSettings()
        {
            var settings = new JsonSerializerSettings
            {
                MissingMemberHandling = MissingMemberHandling.Error,
                DateParseHandling = DateParseHandling.DateTime,
                DateTimeZoneHandling = DateTimeZoneHandling.Unspecified,
            };
            settings.Converters.Add(new StringEnumConverter());
            return settings;
        }
    }
}
