using System;

namespace EM.Sim.Core.Common
{
    /// <summary>
    /// Champ nullable qui doit être écrit dans le fichier, null compris, parce que null y a un sens (période ouverte,
    /// structure toujours active, tournoi international) : un oubli ne doit pas passer pour ce sens-là (ADR-034).
    /// </summary>
    [AttributeUsage(AttributeTargets.Property)]
    public sealed class MustBeWrittenAttribute : Attribute
    {
    }

    /// <summary>
    /// Champ de type valeur qui peut être omis : sa valeur par défaut est alors la bonne (ex. « uncertain » faux).
    /// Sans cet attribut, tout nombre, booléen, date ou énumération non nullable doit être écrit (ADR-034).
    /// </summary>
    [AttributeUsage(AttributeTargets.Property)]
    public sealed class MayBeOmittedAttribute : Attribute
    {
    }
}
