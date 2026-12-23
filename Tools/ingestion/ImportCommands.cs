using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using EM.Data;

namespace EM.Ingestion
{
    /// <summary>Commandes --teams et --import (ADR-046). --teams interroge l'API ; --import ne lit que le cache.</summary>
    public static class ImportCommands
    {
        private static string Iso(DateTimeOffset utc) =>
            utc.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);

        /// <summary>
        /// Pages d'équipe du tournoi (pages vérifiées de teamcodes.json) et fiches réelles déjà dans Data/ : absentes du cache, lues (50
        /// titres par requête) ; lues un autre jour, revérifiées par une requête légère (révision) et relues si elles ont changé.
        /// Rien n'est envoyé si une page du tournoi manque en cache ou si un code utilisé n'est pas vérifié. Code 0 : toutes les pages
        /// sont en cache, consultées le jour courant ; 1 : page manquante, redirection, minuit franchi, arrêt (429, 5xx, réseau,
        /// écriture du cache, autre instance) ou avant envoi ; 2 : arguments, racine, contact.
        /// </summary>
        public static async Task<int> RunTeamsAsync(string titleArg, string root, Func<string, string> getVariable,
            Func<HttpMessageHandler> handlerFactory, IClock clock, Func<string> findRoot, TextWriter output, TextWriter error, CancellationToken ct)
        {
            string title = (titleArg ?? "").Trim();
            if (title.Length == 0) { error.WriteLine("--teams attend le titre de la page du tournoi."); return 2; }
            if (title.Contains('|')) { error.WriteLine("--teams n'accepte qu'un seul titre."); return 2; }

            string contact;
            try { contact = ContactProvider.Read(getVariable); }
            catch (IngestionException ex) { error.WriteLine(ex.Message); return 2; }

            if (root == null) root = findRoot();
            if (string.IsNullOrEmpty(root) || !Directory.Exists(root) || !File.Exists(Path.Combine(root, "PROMPT_MAITRE.md")))
            {
                error.WriteLine("Racine du projet introuvable : le dossier doit contenir PROMPT_MAITRE.md ; utilise --root.");
                return 2;
            }

            if (PendingImportRefusal(root, output)) return 1;
            string cacheDir = Path.Combine(root, "Data", "_cache", "liquipedia");
            var cache = new PageCache(cacheDir, message => error.WriteLine(message));
            var offline = new PageCache(cacheDir, message => error.WriteLine(message)) { Offline = true };
            var state = new Dictionary<string, string>(StringComparer.Ordinal);
            var order = new List<string>();
            try
            {
                using RunLock runLock = RunLock.Acquire(Path.Combine(cacheDir, PageCache.LockFileName));
                // Revérifié sous le verrou : un --apply tué entre la première vérification et la prise du verrou (QA 21, A-m5).
                if (PendingImportRefusal(root, output)) return 1;
                output.WriteLine("== Pages d'équipe : " + title);
                string missingProblem = offline.MissingProblem;
                if (missingProblem != null)
                {
                    output.WriteLine("   Constat : " + PageCache.MissingFileName + " illisible (" + missingProblem + ") : lance --refresh.");
                    output.WriteLine("Rien n'est envoyé (code 1).");
                    return 1;
                }

                if (!new TeamCodeCache(cacheDir).TryLoad(out TeamCodeFile codes, out string codeProblem))
                {
                    output.WriteLine("   Constat : " + (codeProblem ?? "cache de codes d'équipe absent") + " ; lance --teamcodes \"" + title + "\" --refresh-codes.");
                    output.WriteLine("Rien n'est envoyé (code 1).");
                    return 1;
                }

                TournamentResults r = TournamentResultsReader.Read(offline.TryRead, title, codes, offline.MissingDay);
                var absent = r.Issues.Where(i => i.StartsWith("page du tournoi absente", StringComparison.Ordinal) || i.StartsWith("sous-page manquante", StringComparison.Ordinal)).Distinct().ToList();
                foreach (string a in absent) output.WriteLine("   Constat : " + a + " (lance --refresh)");
                if (absent.Count > 0)
                {
                    output.WriteLine("Rien n'est envoyé : toutes les pages du tournoi doivent d'abord être en cache (code 1).");
                    return 1;
                }

                SortedSet<string> used = TeamCodeCollector.Collect(r.PhasePages, null);
                var teams = new SortedSet<string>(StringComparer.Ordinal);
                bool unverified = false;
                foreach (string code in used)
                {
                    if (codes.Codes.TryGetValue(code, out TeamCodeEntry entry) && entry.IsVerified) teams.Add(PageCache.NormalizeTitle(entry.Page));
                    else
                    {
                        output.WriteLine("   Constat : code d'équipe sans page vérifiée : " + code + " (lance --teamcodes \"" + title + "\" --refresh-codes)");
                        unverified = true;
                    }
                }

                if (unverified)
                {
                    output.WriteLine("Rien n'est envoyé : tous les codes utilisés doivent d'abord être vérifiés (code 1).");
                    return 1;
                }

                GameDataCatalog catalog = GameDataCatalog.Load(root);
                if (catalog.Errors.Count > 0)
                {
                    output.WriteLine("   Constat : Data/ ne se charge pas sans erreur (" + catalog.Errors.Count + ") ; première : " + catalog.Errors[0]);
                    output.WriteLine("Rien n'est envoyé : lance Tools/validators (code 1).");
                    return 1;
                }

                ImportIndex index = ImportIndex.Build(catalog);
                foreach (string issue in index.Issues) output.WriteLine("   Constat : " + issue);
                foreach (string indexed in index.AllTitles) teams.Add(indexed);
                // Sous-pages des autres tournois déjà écrits : revérifiées aussi. Celles du tournoi préparé sont exclues, comme à
                // l'import : sa nouvelle lecture les remplace, et --refresh vérifie ses pages actuelles (QA 21, A-m4).
                foreach (string cited in index.CitedTitlesExcept(PageCache.NormalizeTitle(title))) teams.Add(cited);
                foreach (string t in teams) order.Add(t);

                string today = clock.LocalNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                var toFetch = new List<string>();
                var toCheck = new List<string>();
                var records = new Dictionary<string, PageRecord>(StringComparer.Ordinal);
                var missing = new HashSet<string>(StringComparer.Ordinal);
                foreach (string t in order)
                {
                    if (cache.IsKnownMissingOn(t, today)) { state[t] = "manquante (constatée aujourd'hui, non redemandée)"; missing.Add(t); continue; }
                    PageRecord record = cache.TryRead(t);
                    if (record == null) { toFetch.Add(t); continue; }
                    if (record.ConsultedLocalDay == today && !record.IsRedirect) { state[t] = "à jour (consultée le " + today + ")"; continue; }
                    records[t] = record;
                    toCheck.Add(t);
                }

                int batch = LiquipediaClient.MaxTitlesPerRequest;
                int planned = (toCheck.Count + batch - 1) / batch + (toCheck.Count + toFetch.Count + batch - 1) / batch;
                output.WriteLine("   Pages : " + order.Count + " ; à jour : " + state.Count(kv => kv.Value.StartsWith("à jour", StringComparison.Ordinal))
                    + " ; à revérifier : " + toCheck.Count + " ; à lire : " + toFetch.Count + ". Requêtes prévues : " + planned + " au plus (50 titres par lot).");

                using var client = new LiquipediaClient(handlerFactory(), contact, clock, cache, new CadenceState(Path.Combine(cacheDir, PageCache.CadenceFileName)));
                Dictionary<string, LiquipediaClient.RevisionCheck> checks = toCheck.Count > 0
                    ? await client.CheckRevisionsAsync(toCheck, ct).ConfigureAwait(false)
                    : new Dictionary<string, LiquipediaClient.RevisionCheck>(StringComparer.Ordinal);
                string vday = clock.LocalNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                foreach (string t in toCheck)
                {
                    LiquipediaClient.RevisionCheck check = checks[t];
                    PageRecord have = records[t];
                    if (check.Status != LiquipediaClient.RevisionStatus.Exists)
                    {
                        cache.NoteMissing(t, vday);
                        state[t] = check.Detail + " (notée le " + vday + ")";
                        missing.Add(t);
                    }
                    else if (check.Target != null)
                    {
                        state[t] = "devenue une redirection vers « " + check.Target + " » : aucun renommage automatique (ADR-046)";
                        missing.Add(t);
                    }
                    else if (have.RevisionId == check.RevisionId && !have.IsRedirect)
                    {
                        cache.MarkVerified(t, have, vday, Iso(clock.UtcNow));
                        cache.ForgetMissing(t);
                        state[t] = "inchangée (révision " + have.RevisionId + ", vérifiée le " + vday + ", lue le " + (string.IsNullOrEmpty(have.RetrievedLocalDay) ? "jour non gardé" : have.RetrievedLocalDay) + ")";
                    }
                    else toFetch.Add(t);
                }

                if (toFetch.Count > 0)
                {
                    List<PageResult> fetched = await client.FetchFreshAsync(toFetch, ct).ConfigureAwait(false);
                    foreach (PageResult f in fetched)
                    {
                        string t = f.RequestedTitle;
                        if (f.Record == null) { state[t] = "manquante (" + (f.Note ?? "page manquante") + ")"; missing.Add(t); }
                        else if (f.Record.IsRedirect) { state[t] = "redirection non suivie : aucun renommage automatique (ADR-046)"; missing.Add(t); }
                        else state[t] = "lue (révision " + f.Record.RevisionId + ")";
                    }
                }

                foreach (string warning in client.Warnings.Distinct()) error.WriteLine("Avertissement : " + warning);
                foreach (string t in order) output.WriteLine("   " + t + " : " + (state.TryGetValue(t, out string s) ? s : "non traitée"));
                bool allToday = order.All(t => !missing.Contains(t) && cache.TryRead(t)?.ConsultedLocalDay == today);
                bool midnight = clock.LocalNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) != today;
                output.WriteLine("Requêtes envoyées : " + client.RequestCount + ". Cache : " + cache.Directory);
                output.WriteLine("Rien n'a été écrit dans Data/ hors de _cache. Attribution : Liquipedia, CC-BY-SA 3.0.");
                if (midnight) output.WriteLine("Minuit franchi pendant l'exécution : relance --teams (code 1).");
                if (!allToday) output.WriteLine("Les pages d'équipe ne sont pas toutes en cache au " + today + " (code 1).");
                if (midnight || !allToday) return 1;
                output.WriteLine("Toutes les pages d'équipe sont en cache au " + today + " (code 0). Suite : --import \"" + title + "\" --out <dossier hors dépôt>.");
                return 0;
            }
            catch (IngestionException ex)
            {
                error.WriteLine(ex.Message);
                return 1;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                error.WriteLine("Arrêt : erreur inattendue (" + ex.GetType().Name + "). Rien d'autre n'a été fait.");
                return 1;
            }
        }

        /// <summary>
        /// Vrai (avec le constat écrit) si Data/.import-en-cours existe : Data/ est à moitié promu, l'index des fiches n'est pas fiable
        /// et --teams ou --refresh enverraient des requêtes pour des fiches qui vont être défaites (QA 20, m-f). Rien n'est envoyé.
        /// </summary>
        internal static bool PendingImportRefusal(string root, TextWriter output)
        {
            if (!Importer.JournalExists(root)) return false;
            output.WriteLine("   Constat : " + EM.Data.Validation.ValidatorReport.PendingImportMessage);
            output.WriteLine("Rien n'est envoyé (code 1).");
            return true;
        }

        /// <summary>
        /// Import hors ligne (cache seul, aucune requête, pas de contact). Sans apply : essai à blanc dans outDir (hors du dépôt).
        /// Avec apply : écriture dans Data/ après validation complète. Code 0 : fait (ou rien à écrire) ; 1 : refus (rien n'est écrit
        /// dans Data/), échec de l'écriture (Data/ restauré, ou journal conservé si la restauration échoue) ou verrou du cache pris ;
        /// 2 : arguments ou racine.
        /// </summary>
        public static int RunImport(string titleArg, string outDir, bool apply, string root, Func<string> findRoot, TextWriter output, TextWriter error, Action<string> promotionStep = null)
        {
            string title = (titleArg ?? "").Trim();
            if (title.Length == 0) { error.WriteLine("--import attend le titre de la page du tournoi."); return 2; }
            if (title.Contains('|')) { error.WriteLine("--import n'accepte qu'un seul titre."); return 2; }
            if (apply && outDir != null) { error.WriteLine("--apply écrit dans Data/ : --out n'a pas de sens avec lui."); return 2; }
            if (!apply && string.IsNullOrWhiteSpace(outDir)) { error.WriteLine("L'essai à blanc demande --out <dossier hors du dépôt> (ou --apply pour écrire dans Data/)."); return 2; }
            if (root == null) root = findRoot();
            if (string.IsNullOrEmpty(root) || !Directory.Exists(root) || !File.Exists(Path.Combine(root, "PROMPT_MAITRE.md")))
            {
                error.WriteLine("Racine du projet introuvable : le dossier doit contenir PROMPT_MAITRE.md ; utilise --root.");
                return 2;
            }

            if (!apply && Importer.IsInsideProject(root, outDir)) { error.WriteLine("--out doit être hors du dépôt : « " + outDir + " » est dans le projet ou n'est pas un chemin local ordinaire (partage réseau, périphérique)."); return 2; }

            ImportReport report;
            string cacheDir = Path.Combine(root, "Data", "_cache", "liquipedia");
            try
            {
                // Le verrou du cache : un --teams, un --refresh ou un autre import ne change pas le cache pendant la lecture.
                using RunLock runLock = Directory.Exists(cacheDir) ? RunLock.Acquire(Path.Combine(cacheDir, PageCache.LockFileName)) : null;
                report = Importer.Run(new ImportOptions { ProjectRoot = root, Title = title, OutDir = outDir, Apply = apply, PromotionStep = promotionStep }, message => error.WriteLine(message));
            }
            catch (IngestionException ex)
            {
                error.WriteLine(ex.Message);
                return 1;
            }
            catch (Exception ex) when (!(ex is OutOfMemoryException))
            {
                error.WriteLine("Arrêt : erreur inattendue (" + ex.GetType().Name + "). " + (Importer.JournalExists(root)
                    ? "Une écriture dans Data/ a été interrompue : Data/" + Importer.JournalFolder + " existe ; relance --import --apply, qui restaure Data/ avant tout."
                    : "Cet import n'a rien écrit dans Data/."));
                return 1;
            }

            output.WriteLine("== Import : " + title + " (" + (apply ? "écriture dans Data/" : "essai à blanc dans " + Path.GetFullPath(outDir)) + ", cache seulement, aucune requête)");
            foreach (string line in report.Recovery) output.WriteLine("   Reprise : " + line);
            foreach (string note in report.Notes) output.WriteLine("   Constat : " + note);
            if (report.RecoveryRefusal != null)
            {
                output.WriteLine("Journal d'import refusé : " + report.RecoveryRefusal + " (code 1).");
                return 1;
            }

            if (report.RecoveryIncomplete)
            {
                output.WriteLine("Restauration incomplète : Data/" + Importer.JournalFolder + " est conservé ; relance --import --apply pour la reprendre. Rien de plus n'a été écrit (code 1).");
                return 1;
            }

            if (report.PromotionFailure != null)
            {
                output.WriteLine("Échec pendant l'écriture dans Data/ : " + report.PromotionFailure + " (code 1).");
                output.WriteLine("   Écrits avant l'échec : " + (report.Written.Count == 0 ? "aucun" : string.Join(", ", report.Written)));
                foreach (string f in report.Restored) output.WriteLine("   Restauré : " + f);
                foreach (string f in report.Removed) output.WriteLine("   Supprimé : " + f);
                foreach (string f in report.RestoreProblems) output.WriteLine("   Non rétabli : " + f);
                output.WriteLine(report.RestoreProblems.Count == 0
                    ? "Restauration complète : " + report.Restored.Count + " fichier(s) remis en l'état, " + report.Removed.Count + " fichier(s) créé(s) supprimé(s). Data/ est comme avant."
                    : "Restauration incomplète : Data/" + Importer.JournalFolder + " est conservé ; relance --import --apply pour la reprendre.");
                return 1;
            }

            if (report.Refused)
            {
                foreach (string b in report.Blocking) output.WriteLine("   Refus : " + b);
                output.WriteLine("Import refusé : cet import n'a rien écrit dans Data/ (code 1).");
                return 1;
            }

            if (report.StateDay != null) output.WriteLine("   Date d'état : " + report.StateDay);
            foreach (string f in report.Created) output.WriteLine("   Créé : " + f);
            foreach (string f in report.Modified) output.WriteLine("   Modifié : " + f);
            foreach (string f in report.Unchanged) output.WriteLine("   Inchangé : " + f);
            output.WriteLine("Créés : " + report.Created.Count + " ; modifiés : " + report.Modified.Count + " ; inchangés : " + report.Unchanged.Count + ".");
            if (apply)
            {
                output.WriteLine(report.Promoted.Count == 0 ? "Rien à écrire dans Data/." : report.Written.Count + " fichier(s) écrit(s) dans Data/, la date d'état en dernier. Lance dotnet run --project Tools/validators (code 0 exigé avant tout commit).");
            }
            else output.WriteLine("Essai à blanc : rien n'a été écrit dans Data/. Dossier de travail : " + report.WorkRoot);
            output.WriteLine("Attribution : Liquipedia, CC-BY-SA 3.0 (Data/LICENSES.md).");
            return 0;
        }
    }
}
