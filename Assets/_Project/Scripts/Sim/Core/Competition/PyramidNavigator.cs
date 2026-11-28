using System;
using System.Collections.Generic;

namespace EM.Sim.Core.Competition
{
    /// <summary>Lit la pyramide : prochaines étapes accessibles et chemin le plus court jusqu'au Major.</summary>
    public sealed class PyramidNavigator
    {
        private readonly Dictionary<string, CircuitDefinition> _circuits = new Dictionary<string, CircuitDefinition>();
        private readonly Dictionary<string, TierDefinition> _tiers = new Dictionary<string, TierDefinition>();
        private readonly Dictionary<string, List<ProgressionLink>> _outgoing = new Dictionary<string, List<ProgressionLink>>();

        public PyramidNavigator(EcosystemDefinition ecosystem)
        {
            if (ecosystem == null) throw new ArgumentNullException(nameof(ecosystem));
            var errors = Validate(ecosystem);
            if (errors.Count > 0)
            {
                throw new InvalidOperationException("Écosystème invalide (" + ecosystem.Id + ") : " + string.Join(" ; ", errors));
            }

            foreach (var tier in ecosystem.Tiers) _tiers[tier.Id] = tier;
            foreach (var circuit in ecosystem.Circuits)
            {
                _circuits[circuit.Id] = circuit;
                _outgoing[circuit.Id] = new List<ProgressionLink>();
            }

            foreach (var link in ecosystem.Links) _outgoing[link.FromCircuitId].Add(link);
            Ecosystem = ecosystem;
        }

        public EcosystemDefinition Ecosystem { get; }

        public CircuitDefinition Circuit(string circuitId)
        {
            if (circuitId == null || !_circuits.TryGetValue(circuitId, out var circuit))
            {
                throw new KeyNotFoundException("Circuit inconnu : " + circuitId);
            }

            return circuit;
        }

        public TierDefinition TierOf(string circuitId) => _tiers[Circuit(circuitId).TierId];

        public IReadOnlyList<ProgressionLink> NextSteps(string circuitId)
        {
            Circuit(circuitId);
            return _outgoing[circuitId];
        }

        /// <summary>Chemin le plus court (en nombre de passages) jusqu'à un circuit Major ; vide s'il n'existe pas.</summary>
        public IReadOnlyList<string> PathToMajor(string fromCircuitId)
        {
            Circuit(fromCircuitId);
            var previous = new Dictionary<string, string> { [fromCircuitId] = null };
            var queue = new Queue<string>();
            queue.Enqueue(fromCircuitId);
            while (queue.Count > 0)
            {
                string current = queue.Dequeue();
                if (_circuits[current].IsMajor) return BuildPath(previous, current);
                foreach (var link in _outgoing[current])
                {
                    if (previous.ContainsKey(link.ToCircuitId)) continue;
                    previous[link.ToCircuitId] = current;
                    queue.Enqueue(link.ToCircuitId);
                }
            }

            return Array.Empty<string>();
        }

        public static List<string> Validate(EcosystemDefinition ecosystem)
        {
            var errors = new List<string>();
            var tierIds = new HashSet<string>();
            foreach (var tier in ecosystem.Tiers)
            {
                if (!tierIds.Add(tier.Id)) errors.Add("palier en double : " + tier.Id);
            }

            var circuitIds = new HashSet<string>();
            bool hasMajor = false;
            foreach (var circuit in ecosystem.Circuits)
            {
                if (!circuitIds.Add(circuit.Id)) errors.Add("circuit en double : " + circuit.Id);
                if (!tierIds.Contains(circuit.TierId)) errors.Add("palier inconnu pour " + circuit.Id + " : " + circuit.TierId);
                hasMajor |= circuit.IsMajor;
            }

            if (!hasMajor) errors.Add("aucun circuit Major");

            foreach (var link in ecosystem.Links)
            {
                if (!circuitIds.Contains(link.FromCircuitId)) errors.Add("passage depuis un circuit inconnu : " + link.FromCircuitId);
                if (!circuitIds.Contains(link.ToCircuitId)) errors.Add("passage vers un circuit inconnu : " + link.ToCircuitId);
                bool needsValue = link.Rule == ProgressionRule.TopFinishers
                    || link.Rule == ProgressionRule.RankingThreshold
                    || link.Rule == ProgressionRule.RankingPosition;
                if (needsValue && link.Value <= 0) errors.Add("valeur manquante pour " + link.FromCircuitId + " → " + link.ToCircuitId);
            }

            return errors;
        }

        private static IReadOnlyList<string> BuildPath(Dictionary<string, string> previous, string end)
        {
            var path = new List<string>();
            for (string node = end; node != null; node = previous[node]) path.Add(node);
            path.Reverse();
            return path;
        }
    }
}
