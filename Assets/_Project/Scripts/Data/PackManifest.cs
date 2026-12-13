using System;
using System.Collections.Generic;
using EM.Sim.Core.Common;

namespace EM.Data
{
    /// <summary>Nature d'un pack de UserData/packs/ : elle fixe l'origine des entités qu'il peut contenir.</summary>
    public enum PackKind
    {
        /// <summary>Nature absente : refusée. Ne s'écrit jamais dans un fichier.</summary>
        Unknown = 0,

        /// <summary>Données réelles importées (ingestion) : entités d'origine Real.</summary>
        Real = 1,

        /// <summary>Créations de l'utilisateur (menu F1, équipe à soi) : entités d'origine Custom.</summary>
        Custom = 2,

        /// <summary>Noms affichés seulement (dossier names/).</summary>
        Names = 3,
    }

    /// <summary>
    /// Manifeste d'un pack (UserData/packs/&lt;id&gt;/pack.json), jamais versionné (ADR-033, ADR-034). Il porte la provenance
    /// de tout le pack, y compris de ses packs de noms.
    /// </summary>
    public sealed class PackManifest : IDataEntity
    {
        public int SchemaVersion { get; set; }

        /// <summary>Identifiant du pack, égal au nom de son dossier.</summary>
        public string Id { get; set; }

        public PackKind Kind { get; set; }
        public string Label { get; set; }
        public string GameModuleId { get; set; }

        /// <summary>
        /// Date à laquelle valent les blocs privés du pack (profil, personnalité, attributs) : celle de l'état du monde réel
        /// qu'il décrit. Obligatoire pour un pack réel. Le départ d'une carrière se fait à la date d'état de Data/ quand
        /// elle existe (ADR-043), sinon à cette date (ADR-036) : <see cref="GameDataCatalog.CareerStartIssue"/>. Une
        /// date différente de celle de Data/ donne un constat au chargement, le pack est gardé.
        /// </summary>
        [MustBeWritten]
        public DateTime? ReferenceDate { get; set; }

        /// <summary>Licence et crédits des données (ex. « Liquipedia, CC-BY-SA 3.0 ») ; obligatoire pour un pack réel.</summary>
        public string Attribution { get; set; }

        /// <summary>Packs dont celui-ci référence des entités (ex. un joueur personnalisé dans une équipe réelle).</summary>
        public List<string> DependsOn { get; set; } = new List<string>();

        public Provenance Provenance { get; set; }

        /// <summary>Origine des entités admises dans le pack ; Unknown pour un pack de noms, qui n'en contient aucune.</summary>
        public EntityOrigin AllowedOrigin =>
            Kind == PackKind.Real ? EntityOrigin.Real : Kind == PackKind.Custom ? EntityOrigin.Custom : EntityOrigin.Unknown;

        public List<string> Validate()
        {
            var errors = new List<string>();
            if (!DataIds.IsValid(Id)) errors.Add("identifiant de pack invalide (kebab-case ASCII attendu)");
            if (Kind == PackKind.Unknown) errors.Add("nature du pack manquante ou Unknown");
            else if (!Enum.IsDefined(typeof(PackKind), Kind)) errors.Add("nature du pack inconnue");
            ValueChecks.Required(Label, "libellé manquant", errors);
            ValueChecks.Required(GameModuleId, "jeu manquant", errors);
            if (Kind == PackKind.Real)
            {
                ValueChecks.Required(Attribution, "attribution manquante (licence et crédits des données réelles)", errors);
                if (ReferenceDate == null) errors.Add("date de référence manquante : un pack réel décrit le monde à une date");
            }

            var dependencies = new HashSet<string>();
            foreach (var dependency in DependsOn)
            {
                if (string.IsNullOrWhiteSpace(dependency)) errors.Add("dépendance vide");
                else if (dependency == Id) errors.Add("le pack dépend de lui-même");
                else if (!dependencies.Add(dependency)) errors.Add("dépendance en double : " + dependency);
            }

            errors.AddRange(Provenance.ValidateRequired(Provenance));
            if (Kind == PackKind.Real && Provenance != null && Provenance.Status == ProvenanceStatus.Design)
            {
                errors.Add("un pack de données réelles ne peut pas avoir une provenance Design");
            }

            if (Kind == PackKind.Custom && Provenance != null && Provenance.Status != ProvenanceStatus.Unknown && Provenance.Status != ProvenanceStatus.Design)
            {
                errors.Add("un pack personnel a une provenance Design");
            }

            return errors;
        }
    }
}
