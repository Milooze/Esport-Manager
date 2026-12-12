using System;
using System.Collections.Generic;

namespace EM.Sim.Core.Common
{
    /// <summary>Nature de l'entité du jeu de base qu'un nom affiché désigne.</summary>
    public enum NameTarget
    {
        /// <summary>Nature absente : refusée quand elle est écrite. Ne s'écrit jamais dans un fichier.</summary>
        Unknown = 0,
        GameModule = 1,
        Tier = 2,
        Circuit = 3,
        Map = 4,
        Item = 5,
        Sponsor = 6,
    }

    /// <summary>
    /// Pack de noms (dossier names/ d'un pack de UserData/packs/) : il remplace à l'affichage le defaultName d'entités du jeu de base par un nom choisi par
    /// l'utilisateur, sans toucher aux identifiants ni au gameplay. Un nom peut viser une nature d'entité et être daté
    /// (ex. le surnom personnel d'un sponsor, valable pour une période seulement). Sa provenance est celle du manifeste du pack.
    /// </summary>
    public sealed class NamePack
    {
        public int SchemaVersion { get; set; }
        public string Id { get; set; }
        public List<NameEntry> Names { get; set; } = new List<NameEntry>();

        public List<string> Validate()
        {
            var errors = new List<string>();
            ValueChecks.Required(Id, "identifiant manquant", errors);
            var entries = new List<NameEntry>();
            foreach (var entry in Names)
            {
                if (entry == null || string.IsNullOrWhiteSpace(entry.Id) || string.IsNullOrWhiteSpace(entry.Name))
                {
                    errors.Add("nom incomplet");
                    continue;
                }

                if (entry.Target == NameTarget.Unknown || (entry.Target != null && !Enum.IsDefined(typeof(NameTarget), entry.Target.Value)))
                {
                    errors.Add("nom de " + entry.Id + " : nature écrite mais inconnue");
                }

                if (entry.ValidFrom != null && entry.ValidUntil != null && entry.ValidUntil.Value <= entry.ValidFrom.Value)
                {
                    errors.Add("nom de " + entry.Id + " : fin au plus tôt à son début");
                }

                foreach (var other in entries)
                {
                    if (other.Id == entry.Id && other.Target == entry.Target && other.Overlaps(entry))
                    {
                        errors.Add("nom en double pour " + entry.Id + " sur une même période");
                    }
                }

                entries.Add(entry);
            }

            return errors;
        }

        /// <summary>Nom affiché d'une entité, à une date si elle est donnée (sinon le premier nom de cet identifiant).</summary>
        public bool TryGet(string id, NameTarget? target, DateTime? date, out string name)
        {
            foreach (var entry in Names)
            {
                if (entry == null || entry.Id != id) continue;
                if (target != null && entry.Target != null && entry.Target != target) continue;
                if (date != null && !entry.Covers(date.Value)) continue;
                name = entry.Name;
                return true;
            }

            name = null;
            return false;
        }

        public bool TryGet(string id, out string name) => TryGet(id, null, null, out name);
    }

    public sealed class NameEntry
    {
        public string Id { get; set; }

        /// <summary>Nature de l'entité visée ; null = toute entité de cet identifiant.</summary>
        public NameTarget? Target { get; set; }

        public string Name { get; set; }

        /// <summary>Début de validité du nom (inclus) ; null = depuis toujours.</summary>
        public DateTime? ValidFrom { get; set; }

        /// <summary>Fin de validité du nom (exclue) ; null = sans fin.</summary>
        public DateTime? ValidUntil { get; set; }

        public bool Covers(DateTime date) => (ValidFrom == null || date >= ValidFrom.Value) && (ValidUntil == null || date < ValidUntil.Value);

        public bool Overlaps(NameEntry other) =>
            (other.ValidUntil == null || ValidFrom == null || ValidFrom.Value < other.ValidUntil.Value) &&
            (ValidUntil == null || other.ValidFrom == null || other.ValidFrom.Value < ValidUntil.Value);
    }

    /// <summary>Résout un nom affiché : le dernier pack chargé est prioritaire, sinon le defaultName.</summary>
    public sealed class DisplayNames
    {
        private readonly List<NamePack> _packs = new List<NamePack>();

        public IReadOnlyList<NamePack> Packs => _packs;

        public void AddPack(NamePack pack)
        {
            if (pack != null) _packs.Add(pack);
        }

        public string Resolve(string id, string defaultName) => Resolve(id, defaultName, null, null);

        /// <summary>Nom affiché d'une entité d'une nature donnée, à une date donnée ; le defaultName si aucun pack ne le remplace.</summary>
        public string Resolve(string id, string defaultName, NameTarget? target, DateTime? date)
        {
            for (int i = _packs.Count - 1; i >= 0; i--)
            {
                if (_packs[i].TryGet(id, target, date, out var name)) return name;
            }

            return defaultName;
        }
    }
}
