using System.Collections.Generic;

namespace EM.Sim.Core.Diagnostics
{
    /// <summary>Une décision expliquée : chaque mécanique dit ce qu'elle a décidé et pourquoi.</summary>
    public readonly struct DecisionEntry
    {
        public DecisionEntry(string category, string message)
        {
            Category = category;
            Message = message;
        }

        public string Category { get; }
        public string Message { get; }

        public override string ToString() => "[" + Category + "] " + Message;
    }

    /// <summary>Journal lisible des décisions (debug F1, rapport du runner, « pourquoi ? » dans l'interface).</summary>
    public sealed class DecisionLog
    {
        private readonly List<DecisionEntry> _entries = new List<DecisionEntry>();

        public IReadOnlyList<DecisionEntry> Entries => _entries;

        public void Add(string category, string message) => _entries.Add(new DecisionEntry(category, message));

        public void Clear() => _entries.Clear();
    }
}
