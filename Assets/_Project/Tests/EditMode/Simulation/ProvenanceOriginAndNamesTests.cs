using System;
using System.Collections.Generic;
using EM.Sim.Core.Common;
using EM.Tests.Fixtures;
using NUnit.Framework;

namespace EM.Tests.Simulation
{
    /// <summary>Provenance, origine des entités (préfixes réservés) et noms affichés typés et datés.</summary>
    public sealed class ProvenanceOriginAndNamesTests
    {
        private static List<string> Origin(EntityOrigin origin, Provenance provenance, string id)
        {
            var errors = new List<string>();
            EntityOrigins.ValidateId(origin, id, errors);
            EntityOrigins.Validate(origin, provenance, errors);
            return errors;
        }

        [Test]
        public void Sourced_needs_a_real_source_Estimated_needs_a_method_and_doubt_needs_a_note()
        {
            Assert.That(Provenance.ValidateRequired(new Provenance { Status = ProvenanceStatus.Sourced }), Is.EqualTo(new[] { "provenance Sourced sans source" }));
            Assert.That(Provenance.ValidateRequired(new Provenance { Status = ProvenanceStatus.Sourced, Sources = { "  " } }), Is.Not.Empty);
            Assert.That(Provenance.ValidateRequired(new Provenance { Status = ProvenanceStatus.Estimated }), Is.EqualTo(new[] { "provenance Estimated sans méthode dans notes" }));
            Assert.That(Provenance.ValidateRequired(new Provenance { Status = ProvenanceStatus.Unverified, Uncertain = true }), Is.EqualTo(new[] { "valeur incertaine sans explication dans notes" }));
        }

        [Test]
        public void A_provenance_that_says_what_its_status_requires_is_accepted()
        {
            Assert.That(Provenance.ValidateRequired(new Provenance { Status = ProvenanceStatus.Sourced, Sources = { "Titre, URL, consulté le 2026-11-30" } }), Is.Empty);
            Assert.That(Provenance.ValidateRequired(new Provenance { Status = ProvenanceStatus.Estimated, Notes = "Méthode." }), Is.Empty);
            Assert.That(Provenance.ValidateRequired(new Provenance { Status = ProvenanceStatus.Unverified }), Is.Empty);
            Assert.That(Provenance.ValidateRequired(new Provenance { Status = ProvenanceStatus.Design, Uncertain = true, Notes = "Doute." }), Is.Empty);
        }

        [Test]
        public void A_block_provenance_is_optional_prefixed_by_its_block_and_replaces_the_file_one()
        {
            var errors = new List<string>();
            Provenance.ValidateBlock(null, "naissance", errors);
            Assert.That(errors, Is.Empty);
            Provenance.ValidateBlock(new Provenance { Status = ProvenanceStatus.Estimated }, "naissance", errors);
            Assert.That(errors, Is.EqualTo(new[] { "naissance : provenance Estimated sans méthode dans notes" }));

            var file = new Provenance { Status = ProvenanceStatus.Sourced };
            var block = new Provenance { Status = ProvenanceStatus.Estimated };
            Assert.That(Provenance.Effective(block, file), Is.SameAs(block));
            Assert.That(Provenance.Effective(null, file), Is.SameAs(file));
        }

        [TestCase(EntityOrigin.Custom, "custom-a", true)]
        [TestCase(EntityOrigin.Custom, "a", false)]
        [TestCase(EntityOrigin.Custom, "gen-a", false)]
        [TestCase(EntityOrigin.Generated, "gen-7", true)]
        [TestCase(EntityOrigin.Generated, "custom-7", false)]
        [TestCase(EntityOrigin.Fictional, "custom-a", false)]
        [TestCase(EntityOrigin.Fictional, "gen-a", false)]
        [TestCase(EntityOrigin.Real, "gen-a", false)]
        [TestCase(EntityOrigin.Real, "custom-a", false)]
        [TestCase(EntityOrigin.Real, "a", true)]
        [TestCase(EntityOrigin.Fictional, "a", true)]
        public void Reserved_prefixes_belong_to_their_origin_alone(EntityOrigin origin, string id, bool valid)
        {
            var errors = new List<string>();
            EntityOrigins.ValidateId(origin, id, errors);
            Assert.That(errors.Count == 0, Is.EqualTo(valid), string.Join(" ; ", errors));
        }

        [Test]
        public void An_identifier_is_required_whatever_the_origin()
        {
            Assert.That(Origin(EntityOrigin.Fictional, TestWorld.TestProvenance(), " "), Does.Contain("identifiant manquant"));
        }

        [Test]
        public void Origin_and_file_provenance_must_agree()
        {
            Assert.That(Origin(EntityOrigin.Unknown, null, "a"), Is.EqualTo(new[] { "origine manquante ou Unknown" }));
            Assert.That(Origin((EntityOrigin)9, null, "a"), Is.EqualTo(new[] { "origine inconnue : 9" }));
            Assert.That(Origin(EntityOrigin.Real, new Provenance { Status = ProvenanceStatus.Design }, "a"), Is.Not.Empty);
            Assert.That(Origin(EntityOrigin.Fictional, new Provenance { Status = ProvenanceStatus.Sourced }, "a"), Is.Not.Empty);
            Assert.That(Origin(EntityOrigin.Real, new Provenance { Status = ProvenanceStatus.Sourced }, "a"), Is.Empty);
            Assert.That(Origin(EntityOrigin.Generated, TestWorld.TestProvenance(), "gen-1"), Is.Empty);
        }

        [Test]
        public void A_blank_external_identifier_is_refused()
        {
            var errors = new List<string>();
            new ExternalIds { Liquipedia = "  " }.Validate(errors);
            Assert.That(errors, Is.EqualTo(new[] { "identifiant Liquipedia vide" }));
            Assert.That(new ExternalIds().IsEmpty, Is.True);
        }

        [Test]
        public void A_display_name_can_target_a_nature_of_entity()
        {
            var pack = new NamePack { Id = "noms", Names = { new NameEntry { Id = "x", Target = NameTarget.Circuit, Name = "Nom de circuit" } } };
            var names = new DisplayNames();
            names.AddPack(pack);
            Assert.That(names.Resolve("x", "neutre", NameTarget.Circuit, null), Is.EqualTo("Nom de circuit"));
            Assert.That(names.Resolve("x", "neutre", NameTarget.Tier, null), Is.EqualTo("neutre"), "autre nature, même identifiant");
            Assert.That(names.Resolve("x", "neutre"), Is.EqualTo("Nom de circuit"), "sans nature demandée, le nom de cet identifiant");
        }

        [Test]
        public void A_display_name_can_be_dated_and_the_last_pack_wins()
        {
            var first = new NamePack { Id = "un", Names = { new NameEntry { Id = "x", Name = "Ancien", ValidUntil = new DateTime(2022, 1, 1) }, new NameEntry { Id = "x", Name = "Récent", ValidFrom = new DateTime(2022, 1, 1) } } };
            var second = new NamePack { Id = "deux", Names = { new NameEntry { Id = "x", Name = "Prioritaire", ValidFrom = new DateTime(2024, 1, 1) } } };
            var names = new DisplayNames();
            names.AddPack(first);
            Assert.That(names.Resolve("x", "neutre", null, new DateTime(2021, 12, 31)), Is.EqualTo("Ancien"));
            Assert.That(names.Resolve("x", "neutre", null, new DateTime(2022, 1, 1)), Is.EqualTo("Récent"), "la fin est exclue");
            names.AddPack(second);
            Assert.That(names.Resolve("x", "neutre", null, new DateTime(2025, 1, 1)), Is.EqualTo("Prioritaire"));
            Assert.That(names.Resolve("x", "neutre", null, new DateTime(2023, 1, 1)), Is.EqualTo("Récent"), "le second pack ne couvre pas cette date");
            Assert.That(names.Resolve("y", "neutre"), Is.EqualTo("neutre"));
        }

        [Test]
        public void A_name_pack_refuses_unknown_natures_inverted_dates_and_duplicates_on_the_same_period()
        {
            var pack = new NamePack
            {
                Id = "noms",
                Names =
                {
                    new NameEntry { Id = "a", Target = NameTarget.Unknown, Name = "A" },
                    new NameEntry { Id = "b", Name = "B", ValidFrom = new DateTime(2020, 1, 1), ValidUntil = new DateTime(2020, 1, 1) },
                    new NameEntry { Id = "c", Name = "C1" },
                    new NameEntry { Id = "c", Name = "C2", ValidFrom = new DateTime(2020, 1, 1) },
                    new NameEntry { Id = "d", Name = " " },
                },
            };
            var errors = pack.Validate();
            Assert.That(errors.Exists(e => e.Contains("nature écrite mais inconnue")), Is.True);
            Assert.That(errors.Exists(e => e.Contains("fin au plus tôt à son début")), Is.True);
            Assert.That(errors.Exists(e => e.Contains("nom en double pour c")), Is.True);
            Assert.That(errors.Exists(e => e.Contains("nom incomplet")), Is.True);
        }

        [Test]
        public void Distinct_periods_or_distinct_natures_of_the_same_identifier_are_not_duplicates()
        {
            var pack = new NamePack
            {
                Id = "noms",
                Names =
                {
                    new NameEntry { Id = "c", Name = "Avant", ValidUntil = new DateTime(2020, 1, 1) },
                    new NameEntry { Id = "c", Name = "Après", ValidFrom = new DateTime(2020, 1, 1) },
                    new NameEntry { Id = "t", Target = NameTarget.Tier, Name = "Palier" },
                    new NameEntry { Id = "t", Target = NameTarget.Circuit, Name = "Circuit" },
                },
            };
            Assert.That(pack.Validate(), Is.Empty);
        }
    }
}
