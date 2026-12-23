using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using EM.Data;
using EM.Data.Json;
using EM.Sim.Core.Common;
using EM.Sim.Core.Competition;
using EM.Sim.Core.Organizations;

namespace EM.Ingestion
{
    /// <summary>Lecture des champs d'une infobox (texte brut, dates, dotation, lieu) pour l'import (ADR-046). Aucune valeur n'est devinée.</summary>
    public static class InfoboxReader
    {
        private static readonly Regex Tags = new Regex(@"<[^>]*>", RegexOptions.Compiled);
        private static readonly Regex PipedLink = new Regex(@"\[\[(?:[^\]|]*\|)([^\]]*)\]\]", RegexOptions.Compiled);
        private static readonly Regex PlainLink = new Regex(@"\[\[([^\]]*)\]\]", RegexOptions.Compiled);
        private static readonly Regex ExternalLink = new Regex(@"\[(?:https?:)?//\S+(?:\s+([^\]]*))?\]", RegexOptions.Compiled);
        private static readonly Regex SimpleTemplate = new Regex(@"\{\{[^{}]*\}\}", RegexOptions.Compiled);
        private static readonly Regex Spaces = new Regex(@"\s+", RegexOptions.Compiled);
        private static readonly Regex Amount = new Regex(@"^\d{1,3}(,\d{3})+$|^\d+$", RegexOptions.Compiled);

        /// <summary>Texte brut d'une valeur : liens, balises, modèles, références et mises en forme retirés ; espaces fusionnés.</summary>
        public static string Clean(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return string.Empty;
            string text = WikiParser.Preprocess(raw, null);
            string previous;
            do
            {
                previous = text;
                text = SimpleTemplate.Replace(text, string.Empty);
            } while (previous != text);
            text = Regex.Replace(text, @"<br\s*/?>", " ", RegexOptions.IgnoreCase);
            text = Tags.Replace(text, string.Empty);
            text = PipedLink.Replace(text, "$1");
            text = PlainLink.Replace(text, "$1");
            text = ExternalLink.Replace(text, "$1");
            text = text.Replace("'''", string.Empty).Replace("''", string.Empty);
            return Spaces.Replace(text, " ").Trim();
        }

        /// <summary>L'unique infobox de ce nom ; null (problem renseigné) si elle manque, est en double ou si la page est mal formée.</summary>
        public static WikiTemplate FindOne(string wikitext, string name, out string problem)
        {
            problem = null;
            var errors = new List<string>();
            string text = WikiParser.Preprocess(wikitext, errors);
            List<WikiTemplate> found = WikiParser.FindAll(text, name, errors);
            if (errors.Count > 0)
            {
                problem = "page mal formée (" + errors.First() + ")";
                return null;
            }

            if (found.Count != 1)
            {
                problem = name + " attendue une fois, trouvée " + found.Count + " fois";
                return null;
            }

            return found[0];
        }

        /// <summary>Date complète AAAA-MM-JJ ; null si absente, partielle ou illisible.</summary>
        public static DateTime? FullDate(string raw)
        {
            string text = Clean(raw);
            if (!PartialDate.TryParse(text, out PartialDate date) || date.Precision != DatePrecision.Day) return null;
            return date.Earliest;
        }

        /// <summary>Dotation en dollars : entier, séparateurs de milliers admis ; null si absente, illisible ou nulle (jamais 0).</summary>
        public static long? PrizeUsd(string raw)
        {
            string text = Clean(raw);
            if (!Amount.IsMatch(text)) return null;
            if (!long.TryParse(text.Replace(",", string.Empty), NumberStyles.None, CultureInfo.InvariantCulture, out long value) || value <= 0) return null;
            return value;
        }

        /// <summary>Hors ligne : Lan ; en ligne : Online ; les deux mots : Hybrid ; autre ou vide : null.</summary>
        public static Venue? VenueOf(string raw)
        {
            string text = Clean(raw).ToLowerInvariant();
            bool offline = Regex.IsMatch(text, @"\b(offline|lan)\b");
            bool online = Regex.IsMatch(text, @"\bonline\b");
            if (offline && online) return Venue.Hybrid;
            if (offline) return Venue.Lan;
            if (online) return Venue.Online;
            return null;
        }
    }

    /// <summary>Provenance des fiches importées (ADR-046) : Sourced, une source par page lue, jamais le nom d'une personne.</summary>
    public static class ImportProvenance
    {
        public const string StateSourcePrefix = "Liquipedia (https://liquipedia.net/counterstrike/), API MediaWiki — consulté le ";

        /// <summary>« Liquipedia, « titre » (CC-BY-SA 3.0) — permalien — consulté le AAAA-MM-JJ ». Null si la page n'a ni permalien ni jour.</summary>
        public static string Source(string title, string permalink, string day)
        {
            if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(permalink) || string.IsNullOrWhiteSpace(day)) return null;
            return "Liquipedia, « " + title + " » (CC-BY-SA 3.0) — " + permalink + " — consulté le " + day;
        }

        public static Provenance Sourced(IEnumerable<string> sources, string notes) =>
            new Provenance { Status = ProvenanceStatus.Sourced, Sources = sources.ToList(), Notes = notes };
    }

    public sealed class OrganizationOutcome
    {
        /// <summary>La fiche à écrire ; null si le titre n'a pas de structure écrite (voir Problem ou RegionUnmapped).</summary>
        public Organization Organization { get; set; }

        /// <summary>Nom affiché : celui de l'infobox, à défaut le titre.</summary>
        public string DisplayName { get; set; }

        /// <summary>Constat bloquant : page sans infobox lisible.</summary>
        public string Problem { get; set; }

        /// <summary>Raison pour laquelle la structure n'a pas de fiche (dissolution illisible) : un résultat par nom, bloquant seulement si la fiche est déjà dans Data/.</summary>
        public string NotWrittenReason { get; set; }

        /// <summary>Région absente ou sans correspondance dans la table d'import : pas de fiche, le résultat prend un nom.</summary>
        public bool RegionUnmapped { get; set; }

        public string Region { get; set; }
    }

    public static class OrganizationReader
    {
        public const string InfoboxName = "Infobox team";

        public const string Notes = "Champs repris de l'infobox de la page : nom, région (par la table d'import), dissolution. Pays, fondation, abréviation, anciens noms et structure mère ne sont pas repris (ADR-046).";

        public static OrganizationOutcome Read(PageRecord page, string title, string id, ImportMap map, string gameModuleId)
        {
            var outcome = new OrganizationOutcome { DisplayName = title };
            WikiTemplate infobox = InfoboxReader.FindOne(page.Wikitext, InfoboxName, out string problem);
            if (infobox == null)
            {
                outcome.Problem = problem;
                return outcome;
            }

            string name = InfoboxReader.Clean(infobox.Named("name"));
            if (name.Length > 0) outcome.DisplayName = name;

            string rawDisbanded = infobox.Named("disbanded");
            PartialDate? dissolved = null;
            string disbanded = InfoboxReader.Clean(rawDisbanded);
            if (disbanded.Length > 0)
            {
                // « ? » (dissoute, date inconnue) ou tout texte illisible : jamais supposée active (aucune valeur n'est devinée).
                if (!PartialDate.TryParse(disbanded, out PartialDate parsed))
                {
                    outcome.NotWrittenReason = "date de dissolution illisible : la structure n'est pas écrite plutôt que supposée active";
                    return outcome;
                }

                // dissolvedOn est le premier jour sans la structure (exclu) ; « disbanded » est le jour de la dissolution, où elle
                // existe encore et peut jouer : une date complète s'écrit donc au lendemain. Une date partielle reste telle quelle
                // (aucun jour inventé). Précision de l'ADR-046 du 2026-12-23 (QA 21, B21-5).
                if (parsed.Precision == DatePrecision.Day)
                {
                    DateTime next = parsed.Earliest.AddDays(1);
                    if (next.Year > PartialDate.MaxYear)
                    {
                        outcome.NotWrittenReason = "date de dissolution hors des dates admises : la structure n'est pas écrite";
                        return outcome;
                    }

                    parsed = PartialDate.FromDate(next);
                }

                dissolved = parsed;
            }

            string region = InfoboxReader.Clean(infobox.Named("region")).ToLowerInvariant();
            outcome.Region = region;
            string regionId = region.Length == 0 ? null : map.Regions.FirstOrDefault(r => string.Equals(r.SourceRegion, region, StringComparison.OrdinalIgnoreCase))?.RegionId;
            if (regionId == null)
            {
                outcome.RegionUnmapped = true;
                return outcome;
            }

            string source = ImportProvenance.Source(page.Title ?? title, page.Permalink, page.ConsultedLocalDay);
            outcome.Organization = new Organization
            {
                SchemaVersion = DataSchema.CurrentVersion,
                Id = id,
                Origin = EntityOrigin.Real,
                GameModuleId = gameModuleId,
                ExternalIds = new ExternalIds { Liquipedia = PageCache.NormalizeTitle(title) },
                DefaultName = outcome.DisplayName,
                RegionId = regionId,
                DissolvedOn = dissolved,
                Provenance = ImportProvenance.Sourced(new[] { source }, Notes),
            };
            return outcome;
        }
    }

    public sealed class TournamentHeader
    {
        public string Name { get; set; }
        public DateTime Start { get; set; }
        public DateTime End { get; set; }
        public Venue Venue { get; set; }
        public long? PrizePool { get; set; }
        public string CircuitId { get; set; }
        public string RegionId { get; set; }
        public string Problem { get; set; }
    }

    public static class TournamentReader
    {
        public const string InfoboxName = "Infobox league";

        public const string Notes = "Champs repris de l'infobox de la page : nom, dates, lieu, dotation, niveau (rangé par la table d'import, ADR-046). Séries, cartes, phases, participants et dotation par place ne sont pas repris.";

        public const string ResultsNote = " Classement calculé depuis les sous-pages (ADR-044), contrôlé par la dotation.";

        public const string NoResultsNote = " Résultats non écrits : le tournoi finit le jour de la date d'état ou après (ADR-043).";

        public static TournamentHeader Read(PageRecord page, string title, ImportMap map)
        {
            var header = new TournamentHeader { Name = title };
            WikiTemplate infobox = InfoboxReader.FindOne(page.Wikitext, InfoboxName, out string problem);
            if (infobox == null)
            {
                header.Problem = problem;
                return header;
            }

            string name = InfoboxReader.Clean(infobox.Named("name"));
            if (name.Length > 0) header.Name = name;

            DateTime? start = InfoboxReader.FullDate(infobox.Named("sdate"));
            DateTime? end = InfoboxReader.FullDate(infobox.Named("edate"));
            if (start == null || end == null)
            {
                header.Problem = "dates de début et de fin : deux dates complètes AAAA-MM-JJ attendues (sdate, edate)";
                return header;
            }

            header.Start = start.Value;
            header.End = end.Value;

            Venue? venue = InfoboxReader.VenueOf(infobox.Named("type"));
            if (venue == null)
            {
                header.Problem = "lieu (type) absent ou inconnu : le tournoi n'est pas écrit";
                return header;
            }

            header.Venue = venue.Value;
            header.PrizePool = InfoboxReader.PrizeUsd(infobox.Named("prizepoolusd"));

            string tier = InfoboxReader.Clean(infobox.Named("liquipediatier"));
            string publisher = InfoboxReader.Clean(infobox.Named("publishertier"));
            string tierType = InfoboxReader.Clean(infobox.Named("liquipediatiertype"));
            // Un type de niveau (qualification, exhibition, divers…) se range par une entrée qui le vise ; null exige un type absent.
            ImportTier match = tier.Length == 0 ? null : map.Tiers.FirstOrDefault(t =>
                string.Equals(t.SourceTier, tier, StringComparison.OrdinalIgnoreCase)
                && (t.SourcePublisherTier == null || string.Equals(t.SourcePublisherTier, publisher, StringComparison.OrdinalIgnoreCase))
                && (t.SourceTierType == null ? tierType.Length == 0 : string.Equals(t.SourceTierType, tierType, StringComparison.OrdinalIgnoreCase)));
            if (match == null)
            {
                header.Problem = "niveau « " + (tier.Length == 0 ? "absent" : tier) + " » (éditeur « " + (publisher.Length == 0 ? "absent" : publisher) + " », type « " + (tierType.Length == 0 ? "absent" : tierType) + " ») sans correspondance dans la table d'import " + map.Id + " : le tournoi n'est pas écrit";
                return header;
            }

            header.CircuitId = match.CircuitId;
            header.RegionId = match.RegionId;
            if (header.RegionId == null)
            {
                string region = InfoboxReader.Clean(infobox.Named("region")).ToLowerInvariant();
                if (region.Length > 0)
                {
                    header.RegionId = map.Regions.FirstOrDefault(r => string.Equals(r.SourceRegion, region, StringComparison.OrdinalIgnoreCase))?.RegionId;
                    if (header.RegionId == null) header.Problem = "région « " + region + " » du tournoi sans correspondance dans la table d'import : le tournoi n'est pas écrit";
                }
            }

            return header;
        }
    }
}
