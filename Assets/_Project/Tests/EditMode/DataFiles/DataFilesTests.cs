using System;
using System.IO;
using EM.Data;
using EM.Data.Validation;
using EM.Sim.Core.Common;
using EM.Sim.Core.Competition;
using EM.Sim.Core.People;
using EM.Sim.Core.Ratings;
using EM.Sim.Games.CounterStrike.Rules;
using EM.Tests.Fixtures;
using NUnit.Framework;

namespace EM.Tests.DataFiles
{
    /// <summary>Charge et valide tout Data/ : un fichier invalide fait échouer la suite.</summary>
    public sealed class DataFilesTests
    {
        private static GameDataCatalog _catalog;

        [OneTimeSetUp]
        public void LoadOnce() => _catalog = GameDataCatalog.Load(FindRoot());

        internal static string FindRoot()
        {
            try
            {
                return ProjectPaths.FindRoot(Directory.GetCurrentDirectory());
            }
            catch (DirectoryNotFoundException)
            {
                return ProjectPaths.FindRoot(TestContext.CurrentContext.TestDirectory);
            }
        }

        [Test]
        public void All_data_files_load_and_validate() => Assert.That(_catalog.Errors, Is.Empty, string.Join("\n", _catalog.Errors));

        [Test]
        public void Csgo_era_plays_mr15_and_cs2_plays_mr12()
        {
            Assert.That(_catalog.Rulesets.GetAt(new DateTime(2016, 6, 1)).MatchFormat.RoundsPerHalf, Is.EqualTo(15));
            var cs2 = _catalog.Rulesets.GetAt(new DateTime(2024, 6, 1));
            Assert.That(cs2.GameVersion, Is.EqualTo(GameVersion.Cs2));
            Assert.That(cs2.MatchFormat.RoundsPerHalf, Is.EqualTo(12));
            Assert.That(cs2.Utility.HeClearsSmoke, Is.True);
        }

        [Test]
        public void A_game_can_start_in_1999()
        {
            Assert.That(_catalog.Rulesets.GetAt(new DateTime(1999, 12, 31)).GameVersion, Is.EqualTo(GameVersion.Cs1x));
        }

        [Test]
        public void The_loss_counter_is_capped_from_may_2019()
        {
            Assert.That(_catalog.Rulesets.GetAt(new DateTime(2019, 4, 1)).Economy.LossCountCapAfterPayout, Is.Null);
            Assert.That(_catalog.Rulesets.GetAt(new DateTime(2019, 5, 14)).Economy.LossCountCapAfterPayout, Is.EqualTo(4));
            Assert.That(_catalog.Rulesets.GetAt(new DateTime(2026, 11, 28)).Economy.LossCountCapAfterPayout, Is.EqualTo(4));
        }

        [Test]
        public void Every_buy_kit_can_be_priced()
        {
            foreach (var ruleset in _catalog.Rulesets.All)
            {
                foreach (var kit in ruleset.BuyKits)
                {
                    Assert.That(ruleset.KitCost(kit.Type, kit.Side), Is.GreaterThanOrEqualTo(0), ruleset.Id + " " + kit.Type + " " + kit.Side);
                }
            }
        }

        [Test]
        public void Every_mode_a_entry_circuit_leads_to_a_major()
        {
            Assert.That(_catalog.ModeAProfiles, Is.Not.Empty);
            foreach (var ecosystem in _catalog.Ecosystems)
            {
                var navigator = new PyramidNavigator(ecosystem);
                foreach (var profile in _catalog.ModeAProfiles)
                {
                    Assert.That(navigator.PathToMajor(profile.EntryCircuitId), Is.Not.Empty, ecosystem.Id + " / " + profile.Id);
                }
            }
        }

        [Test]
        public void Every_organization_state_plays_in_a_circuit_of_an_ecosystem_in_force()
        {
            Assert.That(_catalog.Organizations, Is.Not.Empty);
            foreach (var club in _catalog.Organizations)
            {
                foreach (var snapshot in club.Snapshots)
                {
                    var date = snapshot.AsOf ?? DateTime.MinValue;
                    bool known = _catalog.Ecosystems.Exists(e => e.IsValidAt(date) && e.RegionIds.Contains(club.RegionId) && e.Circuits.Exists(c => c.Id == snapshot.CircuitId));
                    Assert.That(known, Is.True, club.Id + " " + snapshot.CircuitId);
                }
            }
        }

        [Test]
        public void The_base_game_has_one_rating_model_for_counter_strike()
        {
            var models = _catalog.RatingModels.FindAll(m => m.GameModuleId == "cs");
            Assert.That(models.Count, Is.EqualTo(1));
            var model = _catalog.RatingModelAt("cs", new DateTime(2026, 1, 5));
            Assert.That(model, Is.Not.Null);
            Assert.That(model, Is.SameAs(models[0]));
            Assert.DoesNotThrow(() => new RatingCalculator(model));
        }

        /// <summary>Chaque modèle de niveau de Data/ (une ère antérieure en ajoutera), pas seulement celui du jeu de base.</summary>
        [Test]
        public void Every_resolved_weight_vector_of_every_rating_model_sums_to_one()
        {
            Assert.That(_catalog.RatingModels, Is.Not.Empty);
            foreach (var model in _catalog.RatingModels)
            {
                var calculator = new RatingCalculator(model);
                foreach (var key in TestRatings.AllKeys())
                {
                    double sum = 0;
                    foreach (double weight in calculator.Weights(key))
                    {
                        Assert.That(weight, Is.GreaterThanOrEqualTo(0), model.Id + " " + key);
                        sum += weight;
                    }

                    Assert.That(sum, Is.EqualTo(1).Within(TestRatings.FitTolerance), model.Id + " " + key);
                }
            }
        }

        /// <summary>
        /// Le profil type de chaque clé de chaque modèle de Data/, de 1 à 20 au pas de la fixture, atteint le niveau et n'est
        /// jamais un profil impossible.
        /// </summary>
        [Test]
        public void Every_typical_profile_of_every_rating_model_is_possible()
        {
            Assert.That(_catalog.RatingModels, Is.Not.Empty);
            foreach (var model in _catalog.RatingModels)
            {
                var calculator = new RatingCalculator(model);
                var budget = new AttributeBudget(calculator);
                foreach (var key in TestRatings.AllKeys())
                {
                    for (double level = AttributeScale.Min; level <= AttributeScale.Max; level += TestRatings.LevelStep)
                    {
                        var typical = budget.Typical(key, level);
                        Assert.That(calculator.Level(typical, key), Is.EqualTo(level).Within(TestRatings.FitTolerance), model.Id + " " + key + " à " + level);
                        var problems = budget.CheckProfile(typical, key);
                        Assert.That(problems, Is.Empty, model.Id + " " + key + " à " + level + " : " + string.Join(" ; ", problems));
                    }
                }
            }
        }

        /// <summary>
        /// Valeurs de contrôle de la conception (ADR-042, synthèse du 2026-12-13) sur le modèle du jeu de base, à 15 : un
        /// changement des poids de cs-moderne doit les revoir sciemment.
        /// </summary>
        [Test]
        public void The_typical_profiles_of_the_base_game_match_the_design_control_values()
        {
            var budget = new AttributeBudget(new RatingCalculator(_catalog.RatingModelAt("cs", new DateTime(2026, 1, 5))));
            const double level = 15;
            const double rounding = 0.01;
            var sniper = budget.Typical(new RoleKey(PlayerRole.Sniper, false), level);
            Assert.That(sniper[LevelAttribute.Awp], Is.EqualTo(17.02).Within(rounding), "AWP d'un sniper");
            Assert.That(sniper[LevelAttribute.Leadership], Is.EqualTo(13).Within(rounding), "leadership d'un sniper non IGL : niveau − inclinaison");
            Assert.That(budget.Typical(new RoleKey(PlayerRole.Support, true), level)[LevelAttribute.Leadership], Is.EqualTo(15.30).Within(rounding), "leadership d'un support IGL");
            var iglSniper = budget.Typical(new RoleKey(PlayerRole.Sniper, true), level);
            Assert.That(iglSniper[LevelAttribute.Leadership], Is.EqualTo(15.35).Within(rounding), "leadership d'un sniper IGL");
            Assert.That(iglSniper[LevelAttribute.Awp], Is.EqualTo(16.02).Within(rounding), "AWP d'un sniper IGL");
        }

        [Test]
        public void The_public_base_game_holds_only_fictional_or_public_real_entities()
        {
            foreach (var club in _catalog.Organizations) AssertPublic(club);
            foreach (var player in _catalog.Players) AssertPublic(player);
            foreach (var staff in _catalog.Staff) AssertPublic(staff);
            foreach (var tournament in _catalog.Tournaments) AssertPublic(tournament);
            Assert.That(_catalog.Packs, Is.Empty, "les tests ne chargent jamais un pack local");
        }

        /// <summary>Fictional ou Real, jamais Generated ni Custom ; une entité réelle ne porte rien de privé (ADR-039).</summary>
        private static void AssertPublic(IOriginEntity entity)
        {
            // Is.AnyOf n'existe pas dans le NUnit d'Unity (3.5) : écrire la condition à la main.
            Assert.That(entity.Origin == EntityOrigin.Fictional || entity.Origin == EntityOrigin.Real, Is.True, entity.Id);
            Assert.That(PublicDataRules.Check(entity), Is.Empty, entity.Id);
        }
    }
}
