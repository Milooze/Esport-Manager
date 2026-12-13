using System;
using System.Collections.Generic;
using System.Linq;
using EM.Sim.Core.Common;
using EM.Sim.Core.People;
using EM.Sim.Core.Ratings;
using EM.Sim.Core.Rng;
using EM.Tests.Fixtures;
using NUnit.Framework;

namespace EM.Tests.Simulation
{
    /// <summary>Budget d'attributs (ADR-042) : Fit, profil type et profils impossibles, sur le modèle de test.</summary>
    public sealed class AttributeBudgetTests
    {
        private static RatingCalculator Calculator() => new RatingCalculator(TestRatings.Model());

        private static AttributeBudget Budget() => new AttributeBudget(Calculator());

        /// <summary>Profils bruts tirés dans [1, 20] par le générateur déterministe, avec la graine de la fixture.</summary>
        private static List<AttributeVector> RandomProfiles()
        {
            var rng = new DeterministicRng(TestRatings.Seed);
            var profiles = new List<AttributeVector>(TestRatings.Draws);
            for (int n = 0; n < TestRatings.Draws; n++)
            {
                var profile = new AttributeVector();
                foreach (var attribute in LevelAttributes.All) profile[attribute] = AttributeScale.Min + ((AttributeScale.Max - AttributeScale.Min) * rng.NextDouble());
                profiles.Add(profile);
            }

            return profiles;
        }

        [Test]
        public void Fit_reaches_the_target_within_bounds()
        {
            var calculator = Calculator();
            var budget = new AttributeBudget(calculator);
            var model = TestRatings.Model();
            double spread = model.Profile.MaxSpread;
            double margin = model.Profile.KeyAttributeMaxBelow;
            var profiles = RandomProfiles();
            foreach (var key in TestRatings.AllKeys())
            {
                var weights = calculator.Weights(key);
                var keyAttribute = calculator.KeyAttribute(key);
                foreach (double target in TestRatings.Targets)
                {
                    double top = Math.Min(AttributeScale.Max, target + spread);
                    double bottom = Math.Max(AttributeScale.Min, target - spread);
                    for (int n = 0; n < profiles.Count; n++)
                    {
                        var fitted = budget.Fit(profiles[n], key, target);
                        Assert.That(calculator.Level(fitted, key), Is.EqualTo(target).Within(TestRatings.FitTolerance), key + " → " + target + ", profil " + n);
                        for (int i = 0; i < LevelAttributes.Count; i++)
                        {
                            double value = fitted[LevelAttributes.All[i]];
                            double lower = weights[i] > 0 ? bottom : AttributeScale.Min;
                            if (LevelAttributes.All[i] == keyAttribute) lower = Math.Max(lower, target - margin);
                            if (!(value >= lower && value <= top))
                            {
                                Assert.Fail(key + " → " + target + ", profil " + n + " : " + LevelAttributes.All[i] + " = " + value + " hors de [" + lower + ", " + top + "]");
                            }
                        }
                    }
                }
            }
        }

        [Test]
        public void Fit_is_deterministic_and_idempotent()
        {
            var budget = Budget();
            var profiles = RandomProfiles();
            foreach (var key in TestRatings.AllKeys())
            {
                foreach (double target in TestRatings.Targets)
                {
                    for (int n = 0; n < profiles.Count; n++)
                    {
                        var once = budget.Fit(profiles[n], key, target);
                        var again = budget.Fit(profiles[n], key, target);
                        var twice = budget.Fit(once, key, target);
                        foreach (var attribute in LevelAttributes.All)
                        {
                            Assert.That(again[attribute], Is.EqualTo(once[attribute]), "même entrée, même sortie au bit près");
                            Assert.That(twice[attribute], Is.EqualTo(once[attribute]).Within(TestRatings.Exact), "Fit(Fit(x)) = Fit(x)");
                        }
                    }
                }

                foreach (double level in TestRatings.Levels)
                {
                    var flat = AttributeVector.Flat(level);
                    var fitted = budget.Fit(flat, key, level);
                    foreach (var attribute in LevelAttributes.All) Assert.That(fitted[attribute], Is.EqualTo(level), key + " : un profil plat déjà au niveau reste inchangé");
                }
            }
        }

        [Test]
        public void Fit_does_not_modify_the_raw_profile()
        {
            var raw = TestRatings.Profile(4, (LevelAttribute.Aim, 19));
            var copy = raw.Clone();
            Budget().Fit(raw, new RoleKey(PlayerRole.Rifler, false), 15);
            foreach (var attribute in LevelAttributes.All) Assert.That(raw[attribute], Is.EqualTo(copy[attribute]));
        }

        [Test]
        public void Fit_never_shifts_a_zero_weight_attribute()
        {
            var budget = Budget();
            var rifler = new RoleKey(PlayerRole.Rifler, false);
            var raw = TestRatings.Profile(8, (LevelAttribute.Awp, 3), (LevelAttribute.Leadership, 12));
            var fitted = budget.Fit(raw, rifler, 15);
            Assert.That(fitted[LevelAttribute.Awp], Is.EqualTo(3), "poids nul, dans ses bornes : inchangé");
            Assert.That(fitted[LevelAttribute.Leadership], Is.EqualTo(12));
            Assert.That(fitted[LevelAttribute.Aim], Is.GreaterThan(8), "les attributs pondérés portent l'écart");

            // Poids nul hors de ses bornes : seulement borné (au plus niveau + écart maximal).
            var high = TestRatings.Profile(10, (LevelAttribute.Awp, 19.5));
            Assert.That(budget.Fit(high, rifler, 10)[LevelAttribute.Awp], Is.EqualTo(16));
        }

        [TestCase(0.5)]
        [TestCase(20.5)]
        [TestCase(double.NaN)]
        public void Fit_refuses_a_target_outside_the_scale(double target)
        {
            var budget = Budget();
            var rifler = new RoleKey(PlayerRole.Rifler, false);
            Assert.Throws<ArgumentOutOfRangeException>(() => budget.Fit(AttributeVector.Flat(10), rifler, target));
            Assert.Throws<ArgumentOutOfRangeException>(() => budget.Typical(rifler, target));
        }

        [Test]
        public void The_typical_profile_has_the_target_level_and_the_role_shape()
        {
            var calculator = Calculator();
            var budget = new AttributeBudget(calculator);
            foreach (var key in TestRatings.AllKeys())
            {
                foreach (double level in TestRatings.Targets)
                {
                    var typical = budget.Typical(key, level);
                    Assert.That(calculator.Level(typical, key), Is.EqualTo(level).Within(TestRatings.FitTolerance), key + " à " + level);
                    var problems = budget.CheckProfile(typical, key);
                    Assert.That(problems, Is.Empty, key + " à " + level + " : " + string.Join(" ; ", problems));
                }
            }

            double level15 = TestRatings.TypicalLevel;
            var sniper = budget.Typical(new RoleKey(PlayerRole.Sniper, false), level15);
            var rifler = budget.Typical(new RoleKey(PlayerRole.Rifler, false), level15);
            var iglRifler = budget.Typical(new RoleKey(PlayerRole.Rifler, true), level15);
            Assert.That(sniper[LevelAttribute.Awp], Is.GreaterThan(level15), "AWP du sniper au-dessus du niveau");
            Assert.That(rifler[LevelAttribute.Awp], Is.LessThan(level15), "AWP du fusilier sous le niveau");
            Assert.That(iglRifler[LevelAttribute.Leadership], Is.GreaterThan(rifler[LevelAttribute.Leadership]), "leadership d'un IGL au-dessus de celui d'un non-IGL");
            Assert.That(budget.Typical(new RoleKey(PlayerRole.Sniper, false), level15)[LevelAttribute.Awp], Is.EqualTo(sniper[LevelAttribute.Awp]), "sans tirage : même profil type");
        }

        /// <summary>
        /// La marge de l'attribut clé tient par construction, quels que soient les poids d'un modèle valide. Avec la couche
        /// IGL 0,5 / 0,25 / 0,25 (leadership, sens du jeu, communication), le profil type d'un sniper IGL à 15 avait un
        /// leadership sous le niveau moins la marge, tant que Fit ne posait pas ce plancher (relecture du 2026-12-13,
        /// constat 1).
        /// </summary>
        [Test]
        public void Every_typical_or_fitted_profile_is_possible_whatever_the_weights()
        {
            var model = TestRatings.Model();
            model.Igl.Weights = TestRatings.Vector(0, 0, 0, 0, 0, 0.25, 0.25, 0, 0.5);
            var calculator = new RatingCalculator(model);
            var budget = new AttributeBudget(calculator);
            var profiles = RandomProfiles();
            foreach (var key in TestRatings.AllKeys())
            {
                for (double level = AttributeScale.Min; level <= AttributeScale.Max; level += TestRatings.LevelStep)
                {
                    var problems = budget.CheckProfile(budget.Typical(key, level), key);
                    Assert.That(problems, Is.Empty, "profil type " + key + " à " + level + " : " + string.Join(" ; ", problems));
                }

                foreach (double target in TestRatings.Targets)
                {
                    for (int n = 0; n < profiles.Count; n++)
                    {
                        var problems = budget.CheckProfile(budget.Fit(profiles[n], key, target), key);
                        if (problems.Count > 0) Assert.Fail(key + " → " + target + ", profil " + n + " : " + string.Join(" ; ", problems));
                    }
                }
            }
        }

        /// <summary>
        /// Valeurs figées du profil type sur la fixture, à 15 (poids dyadiques : calcul à la main, au bit près ou presque) :
        /// la moyenne w̄ ne porte que sur les poids positifs.
        /// </summary>
        [Test]
        public void The_typical_profile_values_are_pinned()
        {
            var budget = Budget();
            double level = TestRatings.TypicalLevel;

            // Fusilier : Aim part de 15 + 2 × (0,25 × 7 − 1) = 16,5, ses six voisins de 14,75 ; niveau 15,1875, tous décalés de −0,1875.
            AssertProfile(budget.Typical(new RoleKey(PlayerRole.Rifler, false), level), "Rifler",
                (LevelAttribute.Aim, 16.3125), (LevelAttribute.Reflexes, 14.5625), (LevelAttribute.RecoilControl, 14.5625), (LevelAttribute.Positioning, 14.5625),
                (LevelAttribute.Utility, 14.5625), (LevelAttribute.GameSense, 14.5625), (LevelAttribute.Communication, 14.5625), (LevelAttribute.Awp, 13), (LevelAttribute.Leadership, 13));

            // Sniper : Awp part de 18, ses quatre voisins de 14,25 ; niveau 16,125, tous décalés de −1,125.
            AssertProfile(budget.Typical(new RoleKey(PlayerRole.Sniper, false), level), "Sniper",
                (LevelAttribute.Aim, 13.125), (LevelAttribute.Reflexes, 13.125), (LevelAttribute.RecoilControl, 13), (LevelAttribute.Positioning, 13.125),
                (LevelAttribute.Utility, 13), (LevelAttribute.GameSense, 13.125), (LevelAttribute.Communication, 13), (LevelAttribute.Awp, 16.875), (LevelAttribute.Leadership, 13));

            // Sniper IGL : sept poids positifs ; niveau de départ 16,0625, tous décalés de −1,0625.
            AssertProfile(budget.Typical(new RoleKey(PlayerRole.Sniper, true), level), "Sniper+IGL",
                (LevelAttribute.Aim, 13.25), (LevelAttribute.Reflexes, 13.25), (LevelAttribute.RecoilControl, 13), (LevelAttribute.Positioning, 13.25),
                (LevelAttribute.Utility, 13), (LevelAttribute.GameSense, 13.6875), (LevelAttribute.Communication, 12.375), (LevelAttribute.Awp, 17.1875), (LevelAttribute.Leadership, 14.5625));
        }

        private static void AssertProfile(AttributeVector actual, string label, params (LevelAttribute Attribute, double Value)[] expected)
        {
            Assert.That(expected.Length, Is.EqualTo(LevelAttributes.Count), label + " : neuf valeurs attendues");
            foreach (var item in expected) Assert.That(actual[item.Attribute], Is.EqualTo(item.Value).Within(TestRatings.FitTolerance), label + " " + item.Attribute);
        }

        [Test]
        public void CheckProfile_flags_each_impossible_profile()
        {
            var budget = Budget();
            var rifler = new RoleKey(PlayerRole.Rifler, false);
            var sniper = new RoleKey(PlayerRole.Sniper, false);

            // Niveau 10 (AWP sans poids pour un fusilier) : AWP à 17, au-dessus de 10 + 6.
            Assert.That(budget.CheckProfile(TestRatings.Profile(10, (LevelAttribute.Awp, 17)), rifler), Is.EqualTo(new[] { "Awp au-dessus de l'écart maximal" }));

            // Niveau 12 − 0,125 × 9 = 10,875 : utilitaires à 3, sous 10,875 − 6.
            Assert.That(budget.CheckProfile(TestRatings.Profile(12, (LevelAttribute.Utility, 3)), rifler), Is.EqualTo(new[] { "Utility pondéré sous l'écart maximal" }));

            // Sniper : niveau 0,5 × 9 + 0,5 × 12 = 10,5 ; AWP à 9, sous 10,5 − 1.
            Assert.That(budget.CheckProfile(TestRatings.Profile(12, (LevelAttribute.Awp, 9)), sniper), Is.EqualTo(new[] { "attribut clé Awp trop bas" }));

            // L'attribut clé d'un IGL est celui de la couche : le leadership.
            Assert.That(budget.CheckProfile(TestRatings.Profile(12, (LevelAttribute.Leadership, 9)), new RoleKey(PlayerRole.Rifler, true)), Is.EqualTo(new[] { "attribut clé Leadership trop bas" }));

            // Un attribut hors de l'échelle (ou NaN) ne passe jamais.
            Assert.That(budget.CheckProfile(TestRatings.Profile(12, (LevelAttribute.Aim, double.NaN)), rifler), Is.EqualTo(new[] { "Aim hors de l'échelle" }));

            Assert.That(budget.CheckProfile(AttributeVector.Flat(12), rifler), Is.Empty, "profil plat");
            Assert.That(budget.CheckProfile(TestRatings.Profile(15, (LevelAttribute.Awp, 1)), rifler), Is.Empty, "AWP basse chez un fusilier : poids nul");
            Assert.That(budget.CheckProfile(TestRatings.Profile(15, (LevelAttribute.Leadership, 1)), sniper), Is.Empty, "leadership bas chez un non-IGL");
        }

        [Test]
        public void CheckProfile_messages_carry_no_value()
        {
            var budget = Budget();
            var messages = new List<string>();
            foreach (var key in TestRatings.AllKeys())
            {
                messages.AddRange(budget.CheckProfile(TestRatings.Profile(10, (LevelAttribute.Awp, 19), (LevelAttribute.Leadership, 1), (LevelAttribute.Utility, 1), (LevelAttribute.Aim, 1)), key));
                messages.AddRange(budget.CheckProfile(TestRatings.Profile(10, (LevelAttribute.Reflexes, 0)), key));
            }

            Assert.That(messages, Is.Not.Empty);
            foreach (var message in messages) Assert.That(message.Any(char.IsDigit), Is.False, "un complément ne révèle aucune valeur : " + message);
        }
    }
}
