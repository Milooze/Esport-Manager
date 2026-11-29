using System;
using System.Collections.Generic;
using System.IO;
using EM.Data.Json;
using EM.Sim.Core.Careers;
using EM.Sim.Core.Common;
using EM.Sim.Core.Competition;
using EM.Sim.Games.CounterStrike.Economy;
using EM.Sim.Games.CounterStrike.Rules;

namespace EM.Data
{
    /// <summary>
    /// Données du module CS chargées depuis Data/ (et les packs de UserData/), puis validées.
    /// Les erreurs sont listées, jamais ignorées : un test vérifie qu'il n'y en a aucune.
    /// </summary>
    public sealed class GameDataCatalog
    {
        private GameDataCatalog()
        {
        }

        public RulesetTimeline Rulesets { get; private set; }
        public List<EcosystemDefinition> Ecosystems { get; private set; }
        public List<ModeAProfile> ModeAProfiles { get; private set; }
        public List<ClubProfile> Clubs { get; private set; }
        public List<BuyPolicy> BuyPolicies { get; private set; }
        public DisplayNames Names { get; private set; }
        public List<string> Errors { get; } = new List<string>();

        public static GameDataCatalog Load(string projectRoot)
        {
            if (projectRoot == null) throw new ArgumentNullException(nameof(projectRoot));
            string data = ProjectPaths.DataDirectory(projectRoot);
            var catalog = new GameDataCatalog();

            var rulesets = JsonDataLoader.LoadDirectory<CsRuleset>(Path.Combine(data, "eras", "rulesets"));
            foreach (var ruleset in rulesets)
            {
                foreach (var error in ruleset.Validate()) catalog.Errors.Add("règles " + ruleset.Id + " : " + error);
            }

            catalog.Rulesets = new RulesetTimeline(rulesets);

            catalog.Ecosystems = JsonDataLoader.LoadDirectory<EcosystemDefinition>(Path.Combine(data, "world", "ecosystems"));
            foreach (var ecosystem in catalog.Ecosystems)
            {
                foreach (var error in ecosystem.Validate()) catalog.Errors.Add("écosystème " + ecosystem.Id + " : " + error);
            }

            catalog.ModeAProfiles = JsonDataLoader.LoadDirectory<ModeAProfile>(Path.Combine(data, "world", "careers"));
            foreach (var profile in catalog.ModeAProfiles)
            {
                foreach (var error in profile.Validate()) catalog.Errors.Add("profil " + profile.Id + " : " + error);
            }

            catalog.Clubs = JsonDataLoader.LoadDirectory<ClubProfile>(Path.Combine(data, "teams", "archetypes"));
            foreach (var club in catalog.Clubs)
            {
                foreach (var error in club.Validate()) catalog.Errors.Add("club " + club.Id + " : " + error);
            }

            catalog.BuyPolicies = JsonDataLoader.LoadDirectory<BuyPolicy>(Path.Combine(data, "eras", "buy-policies"));
            if (catalog.BuyPolicies.Count == 0) catalog.Errors.Add("aucun profil d'achat d'IGL");
            foreach (var policy in catalog.BuyPolicies)
            {
                foreach (var error in policy.Validate()) catalog.Errors.Add("profil d'achat " + policy.Id + " : " + error);
            }

            catalog.Names = new DisplayNames();
            var packs = JsonDataLoader.LoadDirectory<NamePack>(Path.Combine(ProjectPaths.UserDataDirectory(projectRoot), "packs"));
            foreach (var pack in packs) catalog.Names.AddPack(pack);

            return catalog;
        }

        /// <summary>Écosystème en vigueur à une date pour une région ; null s'il n'y en a pas.</summary>
        public EcosystemDefinition EcosystemAt(DateTime date, string regionId)
        {
            foreach (var ecosystem in Ecosystems)
            {
                if (ecosystem.IsValidAt(date) && ecosystem.RegionIds.Contains(regionId)) return ecosystem;
            }

            return null;
        }
    }
}
