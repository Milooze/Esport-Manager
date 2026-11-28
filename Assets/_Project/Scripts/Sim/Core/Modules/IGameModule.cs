namespace EM.Sim.Core.Modules
{
    /// <summary>
    /// Un jeu esport simulé (Counter-Strike aujourd'hui ; d'autres jeux en phase 2 du projet).
    /// Le noyau ne connaît que cette interface : règles, économie et moteur de match vivent dans le module.
    /// </summary>
    public interface IGameModule
    {
        /// <summary>Identifiant stable, utilisé dans les données et les sauvegardes (ex. "cs").</summary>
        string Id { get; }

        /// <summary>Nom neutre affiché par défaut ; un pack de noms peut le remplacer.</summary>
        string DefaultDisplayName { get; }
    }
}
