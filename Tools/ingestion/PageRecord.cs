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
