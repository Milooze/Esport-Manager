using System;
using System.Text.Json.Serialization;

namespace EM.Ingestion
{
    /// <summary>Une page en cache : métadonnées de révision et wikitext. Aucun contact dedans.</summary>
    public sealed class PageRecord
    {
        [JsonPropertyName("title")] public string Title { get; set; }
        [JsonPropertyName("pageId")] public long PageId { get; set; }
        [JsonPropertyName("revisionId")] public long RevisionId { get; set; }
        [JsonPropertyName("revisionTimestamp")] public string RevisionTimestamp { get; set; }
        [JsonPropertyName("retrievedAt")] public string RetrievedAt { get; set; }
        [JsonPropertyName("source")] public string Source { get; set; }
        [JsonPropertyName("permalink")] public string Permalink { get; set; }
        [JsonPropertyName("wikitext")] public string Wikitext { get; set; }

        /// <summary>Jour local de consultation (AAAA-MM-JJ), pour « consulté le » (ADR-043) ; retrievedAt reste l'instant UTC.</summary>
        [JsonPropertyName("retrievedLocalDay")] public string RetrievedLocalDay { get; set; }

        /// <summary>Titres demandés que l'API a normalisés en <see cref="Title"/> (fiche d'alias) ; null pour la fiche principale.</summary>
        [JsonPropertyName("aliases")] public System.Collections.Generic.List<string> Aliases { get; set; }

        /// <summary>
        /// Dernier jour local (AAAA-MM-JJ) où l'API a rendu cette même révision comme courante, sans relire le contenu
        /// (ADR-043, précision du 2026-12-17). Absent d'une fiche plus ancienne : le jour de lecture fait foi.
        /// </summary>
        [JsonPropertyName("verifiedLocalDay"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string VerifiedLocalDay { get; set; }

        /// <summary>Instant UTC de cette vérification.</summary>
        [JsonPropertyName("verifiedAt"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string VerifiedAt { get; set; }

        /// <summary>
        /// Jour local où l'API a rendu cette page manquante alors que la fiche était gardée (--refresh) : double de la note de
        /// missing-pages.json, pour que la perte de ce fichier ne lève pas la garde de --results. Effacé quand la page est relue ou vérifiée.
        /// </summary>
        [JsonPropertyName("missingLocalDay"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string MissingLocalDay { get; set; }

        /// <summary>Jour de consultation retenu : le jour de vérification, à défaut le jour de lecture (vide si aucun n'est gardé).</summary>
        [JsonIgnore]
        public string ConsultedLocalDay => !string.IsNullOrEmpty(VerifiedLocalDay) ? VerifiedLocalDay : (RetrievedLocalDay ?? "");

        [JsonIgnore]
        public bool IsRedirect => Wikitext != null && Wikitext.TrimStart().StartsWith("#REDIRECT", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Liste des modèles (espace 10) qu'utilise une page, en cache (fichier « templates~… »). Aucun contact dedans.</summary>
    public sealed class TemplateListRecord
    {
        [JsonPropertyName("title")] public string Title { get; set; }
        [JsonPropertyName("retrievedAt")] public string RetrievedAt { get; set; }
        [JsonPropertyName("retrievedLocalDay")] public string RetrievedLocalDay { get; set; }
        [JsonPropertyName("source")] public string Source { get; set; }
        [JsonPropertyName("templates")] public System.Collections.Generic.List<string> Templates { get; set; }
        [JsonPropertyName("aliases")] public System.Collections.Generic.List<string> Aliases { get; set; }
    }

    public sealed class TemplateListResult
    {
        public string RequestedTitle { get; set; }
        public TemplateListRecord Record { get; set; }
        public bool FromCache { get; set; }
        public string Note { get; set; }
    }

    /// <summary>Résultat par titre demandé.</summary>
    public sealed class PageResult
    {
        public string RequestedTitle { get; set; }
        public PageRecord Record { get; set; }
        public bool FromCache { get; set; }
        public bool Missing { get; set; }
        public string Note { get; set; }
    }
}
