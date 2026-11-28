using System.Collections.Generic;

namespace EM.Sim.Core.Common
{
    /// <summary>
    /// Pack de noms chargeable (ex. noms réels importés dans UserData/packs). Le jeu de base n'affiche que des
    /// noms neutres ; un pack remplace l'affichage sans toucher aux identifiants ni au gameplay.
    /// </summary>
    public sealed class NamePack
    {
        public string Id { get; set; }
        public List<NameEntry> Names { get; set; } = new List<NameEntry>();

        public bool TryGet(string id, out string name)
        {
            foreach (var entry in Names)
            {
                if (entry.Id == id)
                {
                    name = entry.Name;
                    return true;
                }
            }

            name = null;
            return false;
        }
    }

    public sealed class NameEntry
    {
        public string Id { get; set; }
        public string Name { get; set; }
    }

    /// <summary>Résout un nom affiché : le dernier pack chargé est prioritaire, sinon le nom neutre par défaut.</summary>
    public sealed class DisplayNames
    {
        private readonly List<NamePack> _packs = new List<NamePack>();

        public IReadOnlyList<NamePack> Packs => _packs;

        public void AddPack(NamePack pack)
        {
            if (pack != null) _packs.Add(pack);
        }

        public string Resolve(string id, string defaultName)
        {
            for (int i = _packs.Count - 1; i >= 0; i--)
            {
                if (_packs[i].TryGet(id, out var name)) return name;
            }

            return defaultName;
        }
    }
}
