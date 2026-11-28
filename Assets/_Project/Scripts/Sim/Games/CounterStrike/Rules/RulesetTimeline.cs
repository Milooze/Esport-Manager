using System;
using System.Collections.Generic;
using System.Globalization;

namespace EM.Sim.Games.CounterStrike.Rules
{
    /// <summary>Succession datée des règles : le moteur applique celles en vigueur à la date de la partie.</summary>
    public sealed class RulesetTimeline
    {
        private readonly List<CsRuleset> _rulesets;

        public RulesetTimeline(IEnumerable<CsRuleset> rulesets)
        {
            if (rulesets == null) throw new ArgumentNullException(nameof(rulesets));
            _rulesets = new List<CsRuleset>(rulesets);
            if (_rulesets.Count == 0) throw new ArgumentException("Aucune règle fournie.", nameof(rulesets));
            _rulesets.Sort((a, b) => a.ValidFrom.CompareTo(b.ValidFrom));
            for (int i = 1; i < _rulesets.Count; i++)
            {
                if (_rulesets[i].ValidFrom == _rulesets[i - 1].ValidFrom)
                {
                    throw new ArgumentException("Deux règles commencent le même jour : " + _rulesets[i - 1].Id + " et " + _rulesets[i].Id);
                }
            }
        }

        public IReadOnlyList<CsRuleset> All => _rulesets;

        public CsRuleset GetAt(DateTime date)
        {
            CsRuleset current = null;
            foreach (var ruleset in _rulesets)
            {
                if (ruleset.ValidFrom > date) break;
                current = ruleset;
            }

            if (current == null)
            {
                throw new ArgumentOutOfRangeException(nameof(date), "Aucune règle en vigueur le " + date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            }

            return current;
        }
    }
}
