using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using EM.Data;
using EM.Sim.Core.Common;

namespace EM.Ingestion
{
    /// <summary>Identifiant d'une fiche importée (ADR-046) : transformation mécanique du titre canonique, sans table.</summary>
    public static class ImportSlug
    {
        public const string TeamPrefix = "team-";
        public const string EventPrefix = "event-";

        /// <summary>
        /// NFKD, marques retirées, minuscules, tout caractère hors [a-z0-9] devient un tiret, tirets fusionnés et rognés. Un slug
        /// qui commence par un préfixe réservé (custom-, gen-) reçoit celui du type. Null (problem renseigné) si le slug est vide
        /// ou n'est pas un identifiant valide.
        /// </summary>
        public static string Make(string title, string typePrefix, out string problem)
        {
            problem = null;
            string normalized = (title ?? string.Empty).Normalize(NormalizationForm.FormKD);
            var builder = new StringBuilder();
            bool pendingDash = false;
            foreach (char c in normalized)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
                char lower = char.ToLowerInvariant(c);
                if ((lower >= 'a' && lower <= 'z') || (lower >= '0' && lower <= '9'))
                {
                    if (pendingDash && builder.Length > 0) builder.Append('-');
                    pendingDash = false;
                    builder.Append(lower);
                }
                else pendingDash = true;
            }

            string slug = builder.ToString();
            if (slug.Length == 0)
            {
                problem = "titre sans caractère latin ni chiffre : identifiant impossible";
                return null;
            }

            if (slug.StartsWith(EntityOrigins.CustomIdPrefix, StringComparison.Ordinal) || slug.StartsWith(EntityOrigins.GeneratedIdPrefix, StringComparison.Ordinal))
            {
                slug = typePrefix + slug;
            }

            if (!DataIds.IsValid(slug))
            {
                problem = "identifiant invalide pour le titre";
                return null;
            }

            return slug;
        }
    }

    /// <summary>Une source de provenance « Liquipedia, « titre » (CC-BY-SA 3.0) — permalien — consulté le jour » lue en titre et en révision.</summary>
    public sealed class CitedSource
    {
        private static readonly System.Text.RegularExpressions.Regex Pattern = new System.Text.RegularExpressions.Regex(
            @"^Liquipedia, « (?<title>.+?) » \(CC-BY-SA 3\.0\) — \S*[?&]oldid=(?<rev>\d+) — consulté le \d{4}-\d{2}-\d{2}$",
            System.Text.RegularExpressions.RegexOptions.CultureInvariant);

        /// <summary>Titre normalisé de la page citée ; null si la source n'a pas la forme attendue.</summary>
        public string Title { get; private set; }

        /// <summary>Révision analysée (oldid) ; 0 si la source n'a pas la forme attendue.</summary>
        public long Revision { get; private set; }

        public string Text { get; private set; }

        public static CitedSource Parse(string source)
        {
            var result = new CitedSource { Text = source };
            var match = Pattern.Match((source ?? string.Empty).Trim());
            if (match.Success && long.TryParse(match.Groups["rev"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out long revision))
            {
                result.Title = PageCache.NormalizeTitle(match.Groups["title"].Value);
                result.Revision = revision;
            }

            return result;
        }
    }

    /// <summary>
    /// Index titre canonique vers identifiant, reconstruit depuis externalIds.liquipedia des fiches réelles de Data/ (structures
    /// et tournois) : aucune table à part (ADR-046). Le titre est comparé sous sa forme normalisée (espaces, première lettre).
    /// </summary>
    public sealed class ImportIndex
    {
        private readonly Dictionary<string, string> _idByTitle = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly List<string> _organizations = new List<string>();
        private readonly List<string> _tournaments = new List<string>();

        private readonly SortedSet<string> _cited = new SortedSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, List<CitedSource>> _sourcesByTitle = new Dictionary<string, List<CitedSource>>(StringComparer.Ordinal);
        private readonly Dictionary<string, SortedSet<string>> _citedBy = new Dictionary<string, SortedSet<string>>(StringComparer.Ordinal);

        public List<string> Issues { get; } = new List<string>();

        /// <summary>
        /// Entités réelles de Data/ que l'index ne sait pas relire (structure ou tournoi sans identifiant Liquipedia, joueur, staff) :
        /// leur date d'état ne peut pas être revérifiée, donc un réimport les refuse. Une ligne par entité (type et identifiant).
        /// </summary>
        public List<string> UnindexedReal { get; } = new List<string>();

        /// <summary>Titres de toutes les pages citées par les sources des fiches de l'index (sous-pages d'un tournoi comprises), triés.</summary>
        public IEnumerable<string> CitedTitles => _cited;

        /// <summary>
        /// Titres des pages citées par les sources des fiches de l'index autres que celle de <paramref name="owner"/> : la fiche
        /// qu'on réimporte est régénérée depuis ses pages actuelles, ses propres sources ne comptent donc pas (QA 20, I-A).
        /// </summary>
        public IEnumerable<string> CitedTitlesExcept(string owner)
        {
            string key = PageCache.NormalizeTitle(owner);
            return _cited.Where(t => _citedBy[t].Any(o => !string.Equals(o, key, StringComparison.Ordinal)));
        }

        /// <summary>Titres des fiches de l'index (autres que <paramref name="except"/>) dont les sources citent cette page, triés.</summary>
        public List<string> CitedBy(string page, string except = null)
        {
            string skip = except == null ? null : PageCache.NormalizeTitle(except);
            return _citedBy.TryGetValue(PageCache.NormalizeTitle(page), out var owners)
                ? owners.Where(o => !string.Equals(o, skip, StringComparison.Ordinal)).ToList()
                : new List<string>();
        }

        /// <summary>Vrai si ce titre est celui d'un tournoi de l'index.</summary>
        public bool IsTournament(string title) => _tournaments.Contains(PageCache.NormalizeTitle(title));

        /// <summary>Les sources d'une fiche de l'index (titre de page et révision analysée), vide si le titre n'est pas dans l'index.</summary>
        public List<CitedSource> SourcesOf(string title) => _sourcesByTitle.TryGetValue(PageCache.NormalizeTitle(title), out var list) ? list : new List<CitedSource>();

        /// <summary>Titres des structures de l'index, triés (ordre ordinal).</summary>
        public IEnumerable<string> OrganizationTitles => _organizations.OrderBy(t => t, StringComparer.Ordinal);

        /// <summary>Titres des tournois de l'index, triés (ordre ordinal).</summary>
        public IEnumerable<string> TournamentTitles => _tournaments.OrderBy(t => t, StringComparer.Ordinal);

        public IEnumerable<string> AllTitles => OrganizationTitles.Concat(TournamentTitles).OrderBy(t => t, StringComparer.Ordinal);

        public int Count => _idByTitle.Count;

        public string IdOf(string title) => _idByTitle.TryGetValue(PageCache.NormalizeTitle(title), out string id) ? id : null;

        public static ImportIndex Build(GameDataCatalog catalog)
        {
            var index = new ImportIndex();
            foreach (var organization in catalog.Organizations) index.Add(organization?.Origin, organization?.Id, organization?.ExternalIds?.Liquipedia, index._organizations, "structure", organization?.Provenance);
            foreach (var tournament in catalog.Tournaments) index.Add(tournament?.Origin, tournament?.Id, tournament?.ExternalIds?.Liquipedia, index._tournaments, "tournoi", tournament?.Provenance);
            foreach (var player in catalog.Players) if (player?.Origin == EntityOrigin.Real) index.UnindexedReal.Add("joueur " + player.Id);
            foreach (var member in catalog.Staff) if (member?.Origin == EntityOrigin.Real) index.UnindexedReal.Add("staff " + member.Id);
            index.UnindexedReal.Sort(StringComparer.Ordinal);
            return index;
        }

        private void Add(EntityOrigin? origin, string id, string title, List<string> kind, string label, Provenance provenance)
        {
            if (origin != EntityOrigin.Real) return;
            if (string.IsNullOrWhiteSpace(id)) return;
            if (string.IsNullOrWhiteSpace(title))
            {
                UnindexedReal.Add(label + " " + id);
                return;
            }

            string key = PageCache.NormalizeTitle(title);
            if (_idByTitle.TryGetValue(key, out string first))
            {
                Issues.Add("deux fiches de Data/ portent le même titre Liquipedia « " + key + " » (" + first + " et " + id + ")");
                return;
            }

            _idByTitle[key] = id;
            kind.Add(key);
            var sources = new List<CitedSource>();
            foreach (string source in provenance?.Sources ?? new List<string>())
            {
                CitedSource cited = CitedSource.Parse(source);
                sources.Add(cited);
                if (cited.Title == null) continue;
                _cited.Add(cited.Title);
                if (!_citedBy.TryGetValue(cited.Title, out var owners)) _citedBy[cited.Title] = owners = new SortedSet<string>(StringComparer.Ordinal);
                owners.Add(key);
            }

            _sourcesByTitle[key] = sources;
        }
    }
}
