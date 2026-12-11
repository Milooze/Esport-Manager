using System.Runtime.CompilerServices;

namespace EM.Data
{
    /// <summary>
    /// Marque les entités de Data/ qui ont reçu un complément de pack (ADR-040) : elles portent alors des blocs privés,
    /// et DataJsonWriter refuse de les sérialiser, pour qu'une écriture de Data/ ne les renvoie jamais vers le dépôt public.
    /// Défense en profondeur : le rempart reste Tools/validators sans pack, avec le hook de commit. La sauvegarde de partie
    /// aura son propre format (phase 7). La table ne retient pas l'entité : elle disparaît avec elle.
    /// </summary>
    public static class ComplementGuard
    {
        private static readonly ConditionalWeakTable<object, object> Marked = new ConditionalWeakTable<object, object>();
        private static readonly object Lock = new object();
        private static readonly object Mark = new object();

        public static bool IsComplemented(object entity)
        {
            if (entity == null) return false;
            lock (Lock) return Marked.TryGetValue(entity, out _);
        }

        internal static void MarkComplemented(object entity)
        {
            lock (Lock)
            {
                if (!Marked.TryGetValue(entity, out _)) Marked.Add(entity, Mark);
            }
        }
    }
}
