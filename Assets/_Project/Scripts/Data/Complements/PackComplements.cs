using System.Collections.Generic;
using EM.Sim.Core.Common;
using EM.Sim.Core.Organizations;
using EM.Sim.Core.People;

namespace EM.Data
{
    /// <summary>
    /// Complément de pack (ADR-040) : les blocs privés d'une entité réelle de Data/ (personnalité, attributs estimés,
    /// contrats, instantanés de structure), écrits dans un pack Real de UserData/ sous complements/players/, staff/ ou
    /// teams/, un fichier par cible, nommé par son identifiant. Un complément n'est pas une entité d'origine : il n'a ni
    /// Origin ni index commun avec les fiches, ne passe jamais par l'enregistrement des identifiants, et ne crée rien.
    /// Chaque bloc porte sa provenance propre, jamais héritée de celle du fichier, qui décrit le fichier seulement.
    /// </summary>
    public static class PackComplementHeader
    {
        /// <summary>Contrôles d'en-tête communs : identifiant, jeu, identifiants externes et provenance du fichier.</summary>
        public static List<string> Validate(string id, string gameModuleId, ExternalIds externalIds, Provenance provenance)
        {
            var errors = new List<string>();
            if (!DataIds.IsValid(id)) errors.Add("identifiant invalide (kebab-case ASCII attendu)");
            ValueChecks.Required(gameModuleId, "jeu manquant", errors);
            externalIds?.Validate(errors);
            errors.AddRange(Provenance.ValidateRequired(provenance));
            return errors;
        }
    }

    /// <summary>Contrat d'un joueur, rattaché à une appartenance de la cible par structure et début (ADR-040).</summary>
    public sealed class PlayerContractEntry
    {
        /// <summary>Structure du monde simulé de l'appartenance visée.</summary>
        public string OrganizationId { get; set; }

        /// <summary>Structure hors du monde simulé : un contrat n'y a aucun objet, l'entrée est écartée avec un constat.</summary>
        public string OrganizationName { get; set; }

        /// <summary>Début de l'appartenance visée, à précision égale (« 2019 » n'égale pas « 2019-03 »).</summary>
        public PartialDate ValidFrom { get; set; }

        /// <summary>Statut de l'appartenance visée ; facultatif, pour lever une ambiguïté.</summary>
        public MembershipStatus? Status { get; set; }

        public ContractTerms Contract { get; set; }
    }

    /// <summary>Contrat d'un membre du staff, rattaché à un poste de la cible par structure, poste et début (ADR-040).</summary>
    public sealed class StaffContractEntry
    {
        public string OrganizationId { get; set; }
        public string OrganizationName { get; set; }
        public StaffPosition Position { get; set; }
        public PartialDate ValidFrom { get; set; }
        public ContractTerms Contract { get; set; }
    }

    /// <summary>
    /// Blocs privés d'un joueur réel de Data/ : personnalité, tempérament, attributs, détails, contrats. Aucun défaut
    /// (ADR-015) : la propriété n'existe pas, et la clé « flaws » est refusée comme champ inconnu.
    /// </summary>
    public sealed class PlayerComplement : IDataEntity
    {
        public int SchemaVersion { get; set; }
        public string Id { get; set; }
        public string GameModuleId { get; set; }

        /// <summary>Clé de secours : retrouve la cible renommée dans Data/ (ADR-040).</summary>
        public ExternalIds ExternalIds { get; set; }

        public PersonalityProfile Personality { get; set; }
        public TemperamentProfile Temperament { get; set; }
        public List<PlayerRatings> Ratings { get; set; } = new List<PlayerRatings>();
        public PlayerDetails Details { get; set; }
        public List<PlayerContractEntry> Contracts { get; set; } = new List<PlayerContractEntry>();

        /// <summary>Décrit le fichier seulement ; chaque bloc porte la sienne.</summary>
        public Provenance Provenance { get; set; }

        public List<string> Validate() => PackComplementHeader.Validate(Id, GameModuleId, ExternalIds, Provenance);
    }

    /// <summary>Blocs privés d'un membre du staff réel de Data/ : personnalité, attributs, détails, contrats.</summary>
    public sealed class StaffComplement : IDataEntity
    {
        public int SchemaVersion { get; set; }
        public string Id { get; set; }
        public string GameModuleId { get; set; }
        public ExternalIds ExternalIds { get; set; }
        public PersonalityProfile Personality { get; set; }
        public List<StaffRatings> Ratings { get; set; } = new List<StaffRatings>();
        public StaffDetails Details { get; set; }
        public List<StaffContractEntry> Contracts { get; set; } = new List<StaffContractEntry>();
        public Provenance Provenance { get; set; }

        public List<string> Validate() => PackComplementHeader.Validate(Id, GameModuleId, ExternalIds, Provenance);
    }

    /// <summary>Instantanés (finances, ADN, climat, attentes) d'une structure réelle de Data/.</summary>
    public sealed class OrganizationComplement : IDataEntity
    {
        public int SchemaVersion { get; set; }
        public string Id { get; set; }
        public string GameModuleId { get; set; }
        public ExternalIds ExternalIds { get; set; }
        public List<OrganizationSnapshot> Snapshots { get; set; } = new List<OrganizationSnapshot>();
        public Provenance Provenance { get; set; }

        public List<string> Validate() => PackComplementHeader.Validate(Id, GameModuleId, ExternalIds, Provenance);
    }

    /// <summary>Compte, par pack réel, de ce que la fusion des compléments a fait (ADR-040).</summary>
    public sealed class ComplementStats
    {
        public ComplementStats(string packId)
        {
            PackId = packId;
        }

        public string PackId { get; }

        /// <summary>Compléments fusionnés (au moins un bloc gardé).</summary>
        public int Applied { get; internal set; }

        /// <summary>Blocs fusionnés, contrats compris (un par entrée).</summary>
        public int Blocks { get; internal set; }

        /// <summary>Compléments écartés en entier (en-tête, cible, validation après fusion, fichier illisible).</summary>
        public int Discarded { get; internal set; }

        /// <summary>Blocs ou contrats écartés isolément.</summary>
        public int BlocksRefused { get; internal set; }

        /// <summary>Compléments dont la cible a disparu de Data/ et contrats sans correspondance : à reprendre après un import.</summary>
        public int Orphans { get; internal set; }
    }
}
