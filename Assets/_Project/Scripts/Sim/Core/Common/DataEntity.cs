using System.Collections.Generic;

namespace EM.Sim.Core.Common
{
    /// <summary>
    /// Entité écrite dans un fichier de données (Data/ ou pack de UserData/) : un fichier par entité, nommé d'après son
    /// identifiant, avec sa version de schéma et sa provenance.
    /// </summary>
    public interface IDataEntity
    {
        /// <summary>Identifiant stable, en kebab-case ASCII, égal au nom du fichier.</summary>
        string Id { get; }

        /// <summary>Version du schéma du fichier ; le chargement refuse toute autre version que la version courante.</summary>
        int SchemaVersion { get; set; }

        Provenance Provenance { get; }

        /// <summary>Contrôles propres à l'entité ; les références vers d'autres entités se vérifient au niveau du catalogue.</summary>
        List<string> Validate();
    }

    /// <summary>Entité qui peut être réelle, fictive, générée ou personnalisée : joueur, staff, organisation, tournoi.</summary>
    public interface IOriginEntity : IDataEntity
    {
        EntityOrigin Origin { get; }
    }

    /// <summary>D'où vient une entité (ADR-033, ADR-034) ; décide où elle peut vivre et les règles qu'elle suit.</summary>
    public enum EntityOrigin
    {
        /// <summary>Origine absente : refusée. Ne s'écrit jamais dans un fichier.</summary>
        Unknown = 0,

        /// <summary>Personne, structure ou tournoi réels : Data/ n'en admet que l'identité publique, les équipes et les résultats sourcés (ADR-039) ; le reste (personnalité, attributs estimés, finances) vit dans un pack réel de UserData/.</summary>
        Real = 1,

        /// <summary>Entité écrite à la main pour le jeu de base (Data/).</summary>
        Fictional = 2,

        /// <summary>Produite par la simulation (générateur) : vit dans la sauvegarde.</summary>
        Generated = 3,

        /// <summary>Créée par l'utilisateur (menu de triche F1, création de partie) : sauvegarde ou pack personnel.</summary>
        Custom = 4,
    }

    /// <summary>Règles communes aux entités qui portent une origine.</summary>
    public static class EntityOrigins
    {
        /// <summary>
        /// Préfixe réservé aux identifiants des entités créées par l'utilisateur : l'ingestion ne le produit jamais, si bien
        /// qu'un joueur personnalisé ne peut pas entrer en collision avec un joueur réel importé plus tard.
        /// </summary>
        public const string CustomIdPrefix = "custom-";

        /// <summary>Préfixe réservé aux identifiants des entités générées par la simulation (numérotées par la sauvegarde).</summary>
        public const string GeneratedIdPrefix = "gen-";

        /// <summary>
        /// Identifiant présent ; préfixe « custom- » pour une entité personnalisée et « gen- » pour une entité générée, et
        /// pour elles seules : une ingestion ne peut donc pas produire l'identifiant d'une création de l'utilisateur.
        /// </summary>
        public static void ValidateId(EntityOrigin origin, string id, List<string> errors)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                errors.Add("identifiant manquant");
                return;
            }

            if (origin == EntityOrigin.Unknown) return;
            CheckPrefix(origin, EntityOrigin.Custom, CustomIdPrefix, id, errors);
            CheckPrefix(origin, EntityOrigin.Generated, GeneratedIdPrefix, id, errors);
        }

        private static void CheckPrefix(EntityOrigin origin, EntityOrigin owner, string prefix, string id, List<string> errors)
        {
            bool hasPrefix = id.StartsWith(prefix, System.StringComparison.Ordinal);
            if (origin == owner && !hasPrefix) errors.Add("l'identifiant d'une entité " + owner + " commence par « " + prefix + " »");
            else if (origin != owner && hasPrefix) errors.Add("le préfixe « " + prefix + " » est réservé aux entités " + owner);
        }

        /// <summary>
        /// Origine renseignée, et provenance de fichier cohérente avec elle : une entité réelle n'est jamais un choix de
        /// design ; une entité fictive, générée ou personnalisée en est toujours un.
        /// </summary>
        public static void Validate(EntityOrigin origin, Provenance provenance, List<string> errors)
        {
            if (origin == EntityOrigin.Unknown)
            {
                errors.Add("origine manquante ou Unknown");
                return;
            }

            if (!System.Enum.IsDefined(typeof(EntityOrigin), origin))
            {
                errors.Add("origine inconnue : " + (int)origin);
                return;
            }

            if (provenance == null || provenance.Status == ProvenanceStatus.Unknown) return;
            if (origin == EntityOrigin.Real && provenance.Status == ProvenanceStatus.Design)
            {
                errors.Add("une entité réelle ne peut pas avoir une provenance Design");
            }
            else if (origin != EntityOrigin.Real && provenance.Status != ProvenanceStatus.Design)
            {
                errors.Add("une entité " + origin + " a une provenance Design, pas " + provenance.Status);
            }
        }
    }
}
