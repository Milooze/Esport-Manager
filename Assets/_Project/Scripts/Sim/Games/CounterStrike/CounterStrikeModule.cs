using EM.Sim.Core.Modules;

namespace EM.Sim.Games.CounterStrike
{
    /// <summary>Module Counter-Strike : règles datées par version, économie round par round, format des matchs.</summary>
    public sealed class CounterStrikeModule : IGameModule
    {
        public const string ModuleId = "cs";

        public string Id => ModuleId;

        /// <summary>
        /// Nom de la série chez Valve, vrai pour toutes les ères (ADR-041) ; le nom de version relève des règles datées.
        /// Source : Steam, « Franchise - Counter-Strike » (© Valve Corporation), https://store.steampowered.com/sale/cs/, consulté le 2026-12-12.
        /// </summary>
        public string DefaultDisplayName => "Counter-Strike";
    }

    public enum Side
    {
        Terrorists = 0,
        CounterTerrorists = 1,
    }

    public static class SideExtensions
    {
        public static Side Opposite(this Side side) => side == Side.Terrorists ? Side.CounterTerrorists : Side.Terrorists;
    }
}
