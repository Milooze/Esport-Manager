using System;
using System.Collections.Generic;
using System.Linq;
using EM.Sim.Core.Common;
using EM.Sim.Core.Diagnostics;
using EM.Sim.Core.People;
using EM.Sim.Core.Ratings;
using EM.Tests.Fixtures;
using NUnit.Framework;

namespace EM.Tests.Simulation
{
    /// <summary>Modèle du niveau global (ADR-042) : validation, calcul, clé de rôle, familiarité, explication.</summary>
    public sealed class RatingModelTests
    {
        private static RatingCalculator Calculator() => new RatingCalculator(TestRatings.Model());

        private static RoleWeights Role(RatingModel model, PlayerRole role) => model.Roles.First(r => r.Role == role);

        private static AttributeWeight Weight(List<AttributeWeight> weights, LevelAttribute attribute) => weights.First(w => w.Attribute == attribute);

        /// <summary>Mutation du modèle de test et message exact attendu de Validate().</summary>
        private static readonly object[] InvalidModels =
        {
            new object[] { "vecteur déséquilibré", (Action<RatingModel>)(m => Weight(Role(m, PlayerRole.Rifler).Weights, LevelAttribute.Aim).Weight = 0.5), "Rifler : les poids ne font pas 1" },
            new object[] { "attribut manquant", (Action<RatingModel>)(m => Role(m, PlayerRole.Entry).Weights.RemoveAll(w => w.Attribute == LevelAttribute.Awp)), "Entry : attribut Awp manquant" },
            new object[] { "attribut en double", (Action<RatingModel>)(m => Role(m, PlayerRole.Lurker).Weights.Add(new AttributeWeight { Attribute = LevelAttribute.Awp, Weight = 0 })), "Lurker : attribut Awp en double" },
            new object[] { "attribut Unknown", (Action<RatingModel>)(m => Role(m, PlayerRole.Lurker).Weights.Add(new AttributeWeight { Attribute = LevelAttribute.Unknown, Weight = 0 })), "Lurker : attribut manquant ou Unknown" },
            new object[] { "poids négatif", (Action<RatingModel>)(m => Weight(Role(m, PlayerRole.Support).Weights, LevelAttribute.Awp).Weight = -0.125), "Support : poids de Awp négatif ou invalide" },
            new object[] { "poids NaN", (Action<RatingModel>)(m => Weight(Role(m, PlayerRole.Support).Weights, LevelAttribute.Awp).Weight = double.NaN), "Support : poids de Awp négatif ou invalide" },
            new object[] { "rôle en double", (Action<RatingModel>)(m => m.Roles.Add(Role(TestRatings.Model(), PlayerRole.Sniper))), "rôle Sniper en double" },
            new object[] { "rôle manquant", (Action<RatingModel>)(m => m.Roles.RemoveAll(r => r.Role == PlayerRole.SecondEntry)), "rôle SecondEntry manquant" },
            new object[] { "rôle Unknown", (Action<RatingModel>)(m => Role(m, PlayerRole.Rifler).Role = PlayerRole.Unknown), "rôle manquant ou Unknown" },
            new object[] { "InGameLeader dans roles", (Action<RatingModel>)(m => Role(m, PlayerRole.Rifler).Role = PlayerRole.InGameLeader), "rôle InGameLeader : c'est la couche igl" },
            new object[] { "leadership dans un rôle", (Action<RatingModel>)(m =>
            {
                var weights = Role(m, PlayerRole.Rifler).Weights;
                Weight(weights, LevelAttribute.Aim).Weight = 0.125;
                Weight(weights, LevelAttribute.Leadership).Weight = 0.125;
            }), "Rifler : le leadership ne pèse que dans la couche igl" },
            new object[] { "part IGL nulle", (Action<RatingModel>)(m => m.Igl.Share = 0), "couche igl : part hors de ]0, 1[" },
            new object[] { "part IGL de 1", (Action<RatingModel>)(m => m.Igl.Share = 1), "couche igl : part hors de ]0, 1[" },
            new object[] { "leadership nul dans la couche", (Action<RatingModel>)(m =>
            {
                Weight(m.Igl.Weights, LevelAttribute.Leadership).Weight = 0;
                Weight(m.Igl.Weights, LevelAttribute.GameSense).Weight = 0.875;
                m.Igl.KeyAttribute = LevelAttribute.GameSense;
            }), "couche igl : le leadership n'y pèse pas" },
            new object[] { "couche déséquilibrée", (Action<RatingModel>)(m => Weight(m.Igl.Weights, LevelAttribute.Leadership).Weight = 0.5), "couche igl : les poids ne font pas 1" },
            new object[] { "attribut clé sans poids", (Action<RatingModel>)(m => Role(m, PlayerRole.Rifler).KeyAttribute = LevelAttribute.Awp), "Rifler : attribut clé sans poids" },
            new object[] { "attribut clé de la couche sans poids", (Action<RatingModel>)(m => m.Igl.KeyAttribute = LevelAttribute.Aim), "couche igl : attribut clé sans poids" },
            new object[] { "position par défaut InGameLeader", (Action<RatingModel>)(m => m.Igl.DefaultPosition = PlayerRole.InGameLeader), "couche igl : position par défaut invalide" },
            new object[] { "couche absente", (Action<RatingModel>)(m => m.Igl = null), "couche igl manquante" },
            new object[] { "écart maximal nul", (Action<RatingModel>)(m => m.Profile.MaxSpread = 0), "profil : écart maximal hors de ]0, 19]" },
            new object[] { "marge de l'attribut clé au-delà de l'écart", (Action<RatingModel>)(m => m.Profile.KeyAttributeMaxBelow = 7), "profil : marge de l'attribut clé hors de [0, écart maximal]" },
            new object[] { "inclinaison négative", (Action<RatingModel>)(m => m.Profile.TypicalTilt = -1), "profil : inclinaison du profil type négative ou invalide" },
            new object[] { "défaut de familiarité nul", (Action<RatingModel>)(m => m.Familiarity.OtherRoleDefault = 0), "familiarité : défaut d'un autre rôle hors de [1, 20]" },
            new object[] { "seuil de familiarité de 1", (Action<RatingModel>)(m => m.Familiarity.FullFamiliarity = 1), "familiarité : seuil hors de ]1, 20]" },
            new object[] { "pénalité négative", (Action<RatingModel>)(m => m.Familiarity.MaxPenalty = -1), "familiarité : pénalité maximale négative ou invalide" },
            new object[] { "rôle voisin IGL", (Action<RatingModel>)(m => m.Familiarity.RelatedRoles.Add(PlayerRole.InGameLeader)), "familiarité : rôle voisin invalide (rôle de position attendu)" },
            new object[] { "rôle voisin en double", (Action<RatingModel>)(m => m.Familiarity.RelatedRoles.Add(PlayerRole.Entry)), "familiarité : rôle voisin Entry en double" },
            new object[] { "marge de l'attribut clé négative", (Action<RatingModel>)(m => m.Profile.KeyAttributeMaxBelow = -1), "profil : marge de l'attribut clé hors de [0, écart maximal]" },
            new object[] { "écart maximal au-delà de l'échelle", (Action<RatingModel>)(m => m.Profile.MaxSpread = 19.5), "profil : écart maximal hors de ]0, 19]" },
            new object[] { "défaut d'un rôle tenu nul", (Action<RatingModel>)(m => m.Familiarity.HeldRoleDefault = 0), "familiarité : défaut d'un rôle tenu hors de [1, 20]" },
            new object[] { "défaut d'un rôle voisin de 21", (Action<RatingModel>)(m => m.Familiarity.RelatedRoleDefault = 21), "familiarité : défaut d'un rôle voisin hors de [1, 20]" },
            new object[] { "somme des poids à 1 + 1e-6", (Action<RatingModel>)(m => Weight(Role(m, PlayerRole.Rifler).Weights, LevelAttribute.Aim).Weight += 1e-6), "Rifler : les poids ne font pas 1" },
            new object[] { "rôles voisins absents", (Action<RatingModel>)(m => m.Familiarity.RelatedRoles = null), "familiarité : liste des rôles voisins manquante" },
            new object[] { "jeu manquant", (Action<RatingModel>)(m => m.GameModuleId = " "), "jeu manquant" },
            new object[] { "provenance absente", (Action<RatingModel>)(m => m.Provenance = null), "provenance manquante" },
        };

        [Test]
        public void The_test_model_is_valid()
        {
            var errors = TestRatings.Model().Validate();
            Assert.That(errors, Is.Empty, string.Join("\n", errors));
        }

        [TestCaseSource(nameof(InvalidModels))]
        public void An_invalid_model_is_refused(string name, Action<RatingModel> mutate, string expected)
        {
            var model = TestRatings.Model();
            mutate(model);
            var errors = model.Validate();
            Assert.That(errors.Any(e => e == expected), Is.True, name + " : attendu « " + expected + " », lu :\n" + string.Join("\n", errors));
        }

        [Test]
        public void A_calculator_refuses_an_invalid_model()
        {
            var model = TestRatings.Model();
            model.Igl.Share = 1;
            var e = Assert.Throws<ArgumentException>(() => new RatingCalculator(model));
            StringAssert.Contains("couche igl : part hors de ]0, 1[", e.Message);
            Assert.Throws<ArgumentNullException>(() => new RatingCalculator(null));

            // Une liste écrite null est refusée à la lecture d'un fichier, pas depuis le code : l'erreur jointe, pas un plantage.
            var noRelated = TestRatings.Model();
            noRelated.Familiarity.RelatedRoles = null;
            var related = Assert.Throws<ArgumentException>(() => new RatingCalculator(noRelated));
            StringAssert.Contains("familiarité : liste des rôles voisins manquante", related.Message);
        }

        [Test]
        public void A_flat_profile_has_its_value_as_level_in_every_role()
        {
            var calculator = Calculator();
            foreach (double value in TestRatings.Levels)
            {
                foreach (var key in TestRatings.AllKeys())
                {
                    Assert.That(calculator.Level(AttributeVector.Flat(value), key), Is.EqualTo(value).Within(TestRatings.Exact), key + " à " + value);
                }
            }
        }

        [Test]
        public void Raising_an_attribute_by_one_raises_the_level_by_its_weight()
        {
            var calculator = Calculator();
            var baseline = TestRatings.Profile(10, (LevelAttribute.Aim, 13), (LevelAttribute.Awp, 6.5), (LevelAttribute.Leadership, 11));
            foreach (var key in TestRatings.AllKeys())
            {
                var weights = calculator.Weights(key);
                double level = calculator.Level(baseline, key);
                for (int i = 0; i < LevelAttributes.Count; i++)
                {
                    var raised = baseline.Clone();
                    raised[LevelAttributes.All[i]] += 1;
                    Assert.That(calculator.Level(raised, key) - level, Is.EqualTo(weights[i]).Within(TestRatings.Exact), key + " " + LevelAttributes.All[i]);
                }
            }
        }

        [Test]
        public void The_awp_counts_for_a_sniper_and_not_for_a_rifler()
        {
            var calculator = Calculator();
            var low = AttributeVector.Flat(12);
            var high = TestRatings.Profile(12, (LevelAttribute.Awp, 18));
            var rifler = new RoleKey(PlayerRole.Rifler, false);
            var sniper = new RoleKey(PlayerRole.Sniper, false);
            Assert.That(calculator.Level(high, rifler), Is.EqualTo(calculator.Level(low, rifler)));
            Assert.That(calculator.Level(high, sniper), Is.GreaterThan(calculator.Level(low, sniper)));
            Assert.That(calculator.Level(high, sniper) - calculator.Level(low, sniper), Is.EqualTo(3.0).Within(TestRatings.Exact));
        }

        [Test]
        public void Attributes_outside_the_level_do_not_change_it()
        {
            var calculator = Calculator();
            var date = new DateTime(2024, 6, 1);
            var player = TestPeople.FictionalPlayer();
            double before = calculator.Overall(player, date).Value;

            var ratings = player.RatingsAt(date);
            ratings.Mental.Adaptability = 1;
            ratings.Physical.Stamina = 20;
            ratings.Physical.Longevity = 1;
            ratings.Hidden.Potential = 20;
            ratings.RoleFamiliarity.Clear();
            player.Personality = PersonalityProfile.Neutral();
            player.Personality.Ego = 20;
            player.Temperament = TemperamentProfile.Neutral();
            player.Temperament.Composure = 1;
            player.Flaws.Clear();

            Assert.That(calculator.Overall(player, date).Value, Is.EqualTo(before), "le niveau ne lit que les neuf attributs du niveau");
        }

        [Test]
        public void The_igl_layer_mixes_position_and_calling()
        {
            var calculator = Calculator();
            var model = TestRatings.Model();
            var x = TestRatings.Profile(11, (LevelAttribute.Aim, 14.5), (LevelAttribute.GameSense, 16), (LevelAttribute.Communication, 9), (LevelAttribute.Leadership, 17.25));
            double calling = 0;
            foreach (var weight in model.Igl.Weights) calling += weight.Weight * x[weight.Attribute];
            double expected = ((1 - TestRatings.IglShare) * calculator.Level(x, new RoleKey(PlayerRole.Support, false))) + (TestRatings.IglShare * calling);
            Assert.That(calculator.Level(x, new RoleKey(PlayerRole.Support, true)), Is.EqualTo(expected).Within(TestRatings.Exact));
            Assert.That(calculator.KeyAttribute(new RoleKey(PlayerRole.Support, true)), Is.EqualTo(LevelAttribute.Leadership));
            Assert.That(calculator.KeyAttribute(new RoleKey(PlayerRole.Support, false)), Is.EqualTo(LevelAttribute.Utility));
        }

        [Test]
        public void The_role_key_follows_the_profile()
        {
            var model = TestRatings.Model();
            Assert.That(RoleKey.From(Profile((PlayerRole.InGameLeader, true), (PlayerRole.Support, false)), model), Is.EqualTo(new RoleKey(PlayerRole.Support, true)));
            Assert.That(RoleKey.From(Profile((PlayerRole.InGameLeader, true)), model), Is.EqualTo(new RoleKey(PlayerRole.Rifler, true)));
            Assert.That(RoleKey.From(Profile((PlayerRole.Sniper, true), (PlayerRole.InGameLeader, false)), model), Is.EqualTo(new RoleKey(PlayerRole.Sniper, true)));
            Assert.That(RoleKey.From(null, model), Is.EqualTo(new RoleKey(PlayerRole.Rifler, false)));
            Assert.That(RoleKey.From(new PlayerProfile(), model), Is.EqualTo(new RoleKey(PlayerRole.Rifler, false)));
            Assert.That(RoleKey.From(Profile((PlayerRole.InGameLeader, true), (PlayerRole.Lurker, false), (PlayerRole.Entry, false)), model), Is.EqualTo(new RoleKey(PlayerRole.Lurker, true)));
            Assert.That(RoleKey.From(Profile((PlayerRole.Entry, true), (PlayerRole.Lurker, false)), model), Is.EqualTo(new RoleKey(PlayerRole.Entry, false)));
        }

        [Test]
        public void Explain_contributions_sum_to_the_level_and_are_logged()
        {
            var calculator = Calculator();
            var log = new DecisionLog();
            var key = new RoleKey(PlayerRole.Sniper, true);
            var x = TestRatings.Profile(13, (LevelAttribute.Awp, 17.5), (LevelAttribute.Leadership, 14), (LevelAttribute.Utility, 9));
            var breakdown = calculator.Explain(x, key, log);

            Assert.That(breakdown.Key, Is.EqualTo(key));
            Assert.That(breakdown.Level, Is.EqualTo(calculator.Level(x, key)));
            Assert.That(breakdown.Contributions.Sum(c => c.Points), Is.EqualTo(breakdown.Level).Within(TestRatings.Exact));
            Assert.That(breakdown.Contributions.Select(c => c.Attribute).ToList(), Is.EqualTo(LevelAttributes.All.ToList()));
            foreach (var contribution in breakdown.Contributions)
            {
                Assert.That(contribution.Value, Is.EqualTo(x[contribution.Attribute]));
                Assert.That(contribution.Points, Is.EqualTo(contribution.Weight * contribution.Value));
            }

            Assert.That(log.Entries.Count, Is.EqualTo(1));
            Assert.That(log.Entries[0].Category, Is.EqualTo("Niveau"));
            StringAssert.Contains("Sniper+IGL", log.Entries[0].Message);
            Assert.That(calculator.Explain(x, key).Level, Is.EqualTo(breakdown.Level), "sans journal, même niveau");
        }

        [Test]
        public void The_familiarity_penalty_is_linear_and_capped()
        {
            var calculator = Calculator();
            Assert.That(calculator.FamiliarityPenalty(15), Is.EqualTo(0));
            Assert.That(calculator.FamiliarityPenalty(20), Is.EqualTo(0));
            Assert.That(calculator.FamiliarityPenalty(1), Is.EqualTo(3));
            Assert.That(calculator.FamiliarityPenalty(8), Is.EqualTo(1.5));
            Assert.That(calculator.FamiliarityPenalty(0.5), Is.EqualTo(3), "plafonnée à la pénalité maximale");
            Assert.Throws<ArgumentOutOfRangeException>(() => calculator.FamiliarityPenalty(double.NaN));
        }

        [Test]
        public void Familiarity_defaults_follow_the_profile()
        {
            var calculator = Calculator();
            var ratings = FlatRatings(10);
            var profile = Profile((PlayerRole.Rifler, true), (PlayerRole.Support, false));

            Assert.That(calculator.Familiarity(ratings, profile, PlayerRole.Rifler), Is.EqualTo(15), "rôle principal tenu");
            Assert.That(calculator.Familiarity(ratings, profile, PlayerRole.Support), Is.EqualTo(15), "rôle secondaire tenu");
            Assert.That(calculator.Familiarity(ratings, profile, PlayerRole.Entry), Is.EqualTo(8), "rôle voisin");
            Assert.That(calculator.Familiarity(ratings, profile, PlayerRole.Sniper), Is.EqualTo(1), "sniper non tenu");
            Assert.That(calculator.Familiarity(ratings, profile, PlayerRole.InGameLeader), Is.EqualTo(1), "IGL non tenu");
            Assert.That(calculator.Familiarity(ratings, null, PlayerRole.Rifler), Is.EqualTo(15), "sans profil : la position par défaut est tenue");
            Assert.That(calculator.Familiarity(ratings, Profile((PlayerRole.InGameLeader, true)), PlayerRole.Rifler), Is.EqualTo(15), "un IGL seul tient la position par défaut");
            Assert.That(calculator.Familiarity(ratings, Profile((PlayerRole.Sniper, true)), PlayerRole.Entry), Is.EqualTo(1), "le sniper n'est voisin de personne");

            ratings.RoleFamiliarity.Add(new RoleFamiliarity { Role = PlayerRole.Entry, Level = 12.5 });
            Assert.That(calculator.Familiarity(ratings, profile, PlayerRole.Entry), Is.EqualTo(12.5), "une valeur écrite l'emporte");

            Assert.That(calculator.LevelInRole(FlatRatings(10), profile, new RoleKey(PlayerRole.Sniper, false)), Is.EqualTo(7), "familiarité 1 : pénalité maximale");
            Assert.That(calculator.LevelInRole(FlatRatings(10), profile, new RoleKey(PlayerRole.Rifler, false)), Is.EqualTo(10), "rôle tenu : aucune pénalité");
            Assert.That(calculator.LevelInRole(FlatRatings(2), profile, new RoleKey(PlayerRole.Sniper, false)), Is.EqualTo(1), "2 − 3 : borné au bas de l'échelle");

            var igl = FlatRatings(10);
            igl.RoleFamiliarity.Add(new RoleFamiliarity { Role = PlayerRole.Support, Level = 8 });
            igl.RoleFamiliarity.Add(new RoleFamiliarity { Role = PlayerRole.InGameLeader, Level = 1 });
            var iglProfile = Profile((PlayerRole.Support, true), (PlayerRole.InGameLeader, false));
            // 0,75 × 1,5 (support à 8) + 0,25 × 3 (IGL à 1) = 1,875.
            Assert.That(calculator.LevelInRole(igl, iglProfile, new RoleKey(PlayerRole.Support, true)), Is.EqualTo(8.125).Within(TestRatings.Exact));
        }

        [Test]
        public void ExplainInRole_gives_the_familiarity_its_origin_and_the_penalty_and_logs_them()
        {
            var calculator = Calculator();
            var profile = Profile((PlayerRole.Rifler, true), (PlayerRole.Support, false));

            var held = calculator.ExplainInRole(FlatRatings(10), profile, new RoleKey(PlayerRole.Rifler, false));
            AssertReading(held.Position, PlayerRole.Rifler, 15, FamiliarityOrigin.HeldRole, 0);
            Assert.That(held.Calling, Is.Null, "sans couche IGL, pas de familiarité d'appel");
            Assert.That(held.LevelInRole, Is.EqualTo(10));

            AssertReading(calculator.ExplainInRole(FlatRatings(10), profile, new RoleKey(PlayerRole.Entry, false)).Position, PlayerRole.Entry, 8, FamiliarityOrigin.RelatedRole, 1.5);
            var other = calculator.ExplainInRole(FlatRatings(10), profile, new RoleKey(PlayerRole.Sniper, false));
            AssertReading(other.Position, PlayerRole.Sniper, 1, FamiliarityOrigin.OtherRole, 3);
            Assert.That(other.Floored, Is.False);

            var floored = calculator.ExplainInRole(FlatRatings(2), profile, new RoleKey(PlayerRole.Sniper, false));
            Assert.That(floored.Penalty, Is.EqualTo(3));
            Assert.That(floored.LevelInRole, Is.EqualTo(1));
            Assert.That(floored.Floored, Is.True, "2 − 3 : borné au bas de l'échelle");

            var igl = FlatRatings(10);
            igl.RoleFamiliarity.Add(new RoleFamiliarity { Role = PlayerRole.Support, Level = 8 });
            igl.RoleFamiliarity.Add(new RoleFamiliarity { Role = PlayerRole.InGameLeader, Level = 1 });
            var iglProfile = Profile((PlayerRole.Support, true), (PlayerRole.InGameLeader, false));
            var key = new RoleKey(PlayerRole.Support, true);
            var log = new DecisionLog();
            var breakdown = calculator.ExplainInRole(igl, iglProfile, key, log);
            Assert.That(breakdown.Key, Is.EqualTo(key));
            Assert.That(breakdown.Level, Is.EqualTo(10).Within(TestRatings.Exact));
            AssertReading(breakdown.Position, PlayerRole.Support, 8, FamiliarityOrigin.Written, 1.5);
            AssertReading(breakdown.Calling, PlayerRole.InGameLeader, 1, FamiliarityOrigin.Written, 3);
            Assert.That(breakdown.Penalty, Is.EqualTo(1.875).Within(TestRatings.Exact), "0,75 × 1,5 + 0,25 × 3");
            Assert.That(breakdown.LevelInRole, Is.EqualTo(calculator.LevelInRole(igl, iglProfile, key)), "même calcul que LevelInRole");

            Assert.That(log.Entries.Count, Is.EqualTo(1));
            Assert.That(log.Entries[0].Category, Is.EqualTo(RatingCalculator.LogCategory));
            StringAssert.Contains("Support+IGL", log.Entries[0].Message);
            StringAssert.Contains("valeur écrite", log.Entries[0].Message);
            StringAssert.Contains("niveau 10.00", log.Entries[0].Message);
            Assert.Throws<ArgumentNullException>(() => calculator.ExplainInRole(null, iglProfile, key));
        }

        private static void AssertReading(FamiliarityReading reading, PlayerRole role, double value, FamiliarityOrigin origin, double penalty)
        {
            Assert.That(reading, Is.Not.Null, role.ToString());
            Assert.That(reading.Role, Is.EqualTo(role));
            Assert.That(reading.Value, Is.EqualTo(value), role + " : familiarité");
            Assert.That(reading.Origin, Is.EqualTo(origin), role + " : origine");
            Assert.That(reading.Penalty, Is.EqualTo(penalty).Within(TestRatings.Exact), role + " : pénalité");
        }

        [Test]
        public void Overall_reads_the_snapshot_in_force()
        {
            var calculator = Calculator();
            var player = TestPeople.FictionalPlayer();
            player.Ratings.Clear();
            Assert.That(calculator.Overall(player, new DateTime(2024, 6, 1)), Is.Null, "sans instantané");

            player.Ratings.Add(FlatRatings(10, new DateTime(2024, 1, 1)));
            player.Ratings.Add(FlatRatings(14, new DateTime(2025, 1, 1)));
            Assert.That(calculator.Overall(player, new DateTime(2023, 12, 31)), Is.Null, "avant le premier instantané");
            Assert.That(calculator.Overall(player, new DateTime(2024, 6, 1)), Is.EqualTo(10).Within(TestRatings.Exact));
            Assert.That(calculator.Overall(player, new DateTime(2025, 1, 1)), Is.EqualTo(14).Within(TestRatings.Exact));

            // Sous la clé du profil : sniper principal et IGL secondaire.
            var key = RoleKey.From(player.Profile, TestRatings.Model());
            Assert.That(key, Is.EqualTo(new RoleKey(PlayerRole.Sniper, true)));
            var snapshot = player.RatingsAt(new DateTime(2025, 6, 1));
            snapshot.Technical.Awp = 18;
            Assert.That(calculator.Overall(player, new DateTime(2025, 6, 1)), Is.EqualTo(calculator.Level(AttributeVector.From(snapshot), key)));
        }

        [Test]
        public void The_level_never_depends_on_nationality_or_birth_year()
        {
            var calculator = Calculator();
            var date = new DateTime(2024, 6, 1);
            var first = TestPeople.FictionalPlayer();
            var second = TestPeople.FictionalPlayer();
            second.Identity.Nationalities.Clear();
            second.Identity.Nationalities.Add("br");
            second.Birth.Date = new PartialDate(1995, 2, 3);
            Assert.That(calculator.Overall(second, date), Is.EqualTo(calculator.Overall(first, date)));
        }

        [Test]
        public void An_attribute_vector_copies_only_the_nine_level_attributes()
        {
            var ratings = TestPeople.Ratings(null);
            var vector = AttributeVector.From(ratings);
            Assert.That(vector[LevelAttribute.Awp], Is.EqualTo(16.5));
            Assert.That(vector[LevelAttribute.Leadership], Is.EqualTo(10));

            var target = TestPeople.Ratings(null);
            AttributeVector.Flat(7).ApplyTo(target);
            Assert.That(target.Technical.Aim, Is.EqualTo(7));
            Assert.That(target.Mental.Leadership, Is.EqualTo(7));
            Assert.That(target.Mental.Adaptability, Is.EqualTo(12), "hors du niveau : inchangé");
            Assert.That(target.Hidden.Potential, Is.EqualTo(17), "hors du niveau : inchangé");
            Assert.Throws<ArgumentOutOfRangeException>(() => LevelAttributes.Index(LevelAttribute.Unknown));
            Assert.Throws<ArgumentException>(() => Calculator().Level(vector, new RoleKey(PlayerRole.InGameLeader, false)));
        }

        /// <summary>
        /// Correspondance attribut du niveau ↔ champ de l'instantané, champ par champ, avec neuf valeurs distinctes : un
        /// échange de deux champs dans Get, Set, From ou ApplyTo fausserait en silence le niveau de chaque joueur
        /// (relecture du 2026-12-13, constat 2). Les champs sont lus et écrits ici directement, sans la correspondance testée.
        /// </summary>
        [Test]
        public void Each_level_attribute_maps_to_its_own_field()
        {
            var ratings = TestPeople.Ratings(null);
            ratings.Technical.Aim = 1.5;
            ratings.Technical.Reflexes = 2.5;
            ratings.Technical.RecoilControl = 3.5;
            ratings.Technical.Positioning = 4.5;
            ratings.Technical.Utility = 5.5;
            ratings.Technical.GameSense = 6.5;
            ratings.Technical.Communication = 7.5;
            ratings.Technical.Awp = 8.5;
            ratings.Mental.Leadership = 9.5;
            var expected = new (LevelAttribute Attribute, double Value)[]
            {
                (LevelAttribute.Aim, 1.5), (LevelAttribute.Reflexes, 2.5), (LevelAttribute.RecoilControl, 3.5), (LevelAttribute.Positioning, 4.5),
                (LevelAttribute.Utility, 5.5), (LevelAttribute.GameSense, 6.5), (LevelAttribute.Communication, 7.5), (LevelAttribute.Awp, 8.5),
                (LevelAttribute.Leadership, 9.5),
            };

            var vector = AttributeVector.From(ratings);
            foreach (var item in expected)
            {
                Assert.That(LevelAttributes.Get(ratings, item.Attribute), Is.EqualTo(item.Value), "Get " + item.Attribute);
                Assert.That(vector[item.Attribute], Is.EqualTo(item.Value), "From " + item.Attribute);
            }

            var written = TestPeople.Ratings(null);
            vector.ApplyTo(written);
            AssertFields(written, "ApplyTo", 1.5, 2.5, 3.5, 4.5, 5.5, 6.5, 7.5, 8.5, 9.5);

            // Set ne touche que son champ.
            for (int i = 0; i < expected.Length; i++)
            {
                var one = TestPeople.Ratings(null);
                AttributeVector.From(ratings).ApplyTo(one);
                LevelAttributes.Set(one, expected[i].Attribute, 19.75);
                var values = expected.Select(e => e.Value).ToArray();
                values[i] = 19.75;
                AssertFields(one, "Set " + expected[i].Attribute, values);
            }
        }

        /// <summary>Les neuf champs lus directement, dans l'ordre de l'énumération.</summary>
        private static void AssertFields(PlayerRatings ratings, string label, params double[] values)
        {
            Assert.That(ratings.Technical.Aim, Is.EqualTo(values[0]), label + " : Aim");
            Assert.That(ratings.Technical.Reflexes, Is.EqualTo(values[1]), label + " : Reflexes");
            Assert.That(ratings.Technical.RecoilControl, Is.EqualTo(values[2]), label + " : RecoilControl");
            Assert.That(ratings.Technical.Positioning, Is.EqualTo(values[3]), label + " : Positioning");
            Assert.That(ratings.Technical.Utility, Is.EqualTo(values[4]), label + " : Utility");
            Assert.That(ratings.Technical.GameSense, Is.EqualTo(values[5]), label + " : GameSense");
            Assert.That(ratings.Technical.Communication, Is.EqualTo(values[6]), label + " : Communication");
            Assert.That(ratings.Technical.Awp, Is.EqualTo(values[7]), label + " : Awp");
            Assert.That(ratings.Mental.Leadership, Is.EqualTo(values[8]), label + " : Leadership");
        }

        internal static PlayerProfile Profile(params (PlayerRole Role, bool Primary)[] roles)
        {
            var profile = new PlayerProfile();
            foreach (var role in roles) profile.Roles.Add(new RoleAssignment { Role = role.Role, Primary = role.Primary });
            return profile;
        }

        private static PlayerRatings FlatRatings(double value, DateTime? asOf = null)
        {
            var ratings = TestPeople.Ratings(asOf);
            ratings.RoleFamiliarity.Clear();
            AttributeVector.Flat(value).ApplyTo(ratings);
            return ratings;
        }
    }
}
