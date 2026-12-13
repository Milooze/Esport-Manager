using System;
using EM.Sim.Core.People;

namespace EM.Sim.Core.Ratings
{
    /// <summary>
    /// Les neuf attributs du niveau d'un joueur, rangés dans l'ordre de <see cref="LevelAttributes.All"/> : ce que lisent
    /// le calcul du niveau et le budget d'attributs, sans toucher à l'instantané d'origine.
    /// </summary>
    public sealed class AttributeVector
    {
        private readonly double[] _values = new double[LevelAttributes.Count];

        public double this[LevelAttribute attribute]
        {
            get => _values[LevelAttributes.Index(attribute)];
            set => _values[LevelAttributes.Index(attribute)] = value;
        }

        /// <summary>Copie des neuf attributs d'un instantané (blocs techniques et mentaux requis).</summary>
        public static AttributeVector From(PlayerRatings ratings)
        {
            if (ratings == null) throw new ArgumentNullException(nameof(ratings));
            var vector = new AttributeVector();
            for (int i = 0; i < vector._values.Length; i++) vector._values[i] = LevelAttributes.Get(ratings, LevelAttributes.All[i]);
            return vector;
        }

        /// <summary>Profil plat : les neuf attributs à la même valeur.</summary>
        public static AttributeVector Flat(double value)
        {
            var vector = new AttributeVector();
            for (int i = 0; i < vector._values.Length; i++) vector._values[i] = value;
            return vector;
        }

        /// <summary>Écrit les neuf attributs dans un instantané, et rien d'autre (blocs techniques et mentaux requis).</summary>
        public void ApplyTo(PlayerRatings ratings)
        {
            if (ratings == null) throw new ArgumentNullException(nameof(ratings));
            for (int i = 0; i < _values.Length; i++) LevelAttributes.Set(ratings, LevelAttributes.All[i], _values[i]);
        }

        public AttributeVector Clone()
        {
            var copy = new AttributeVector();
            Array.Copy(_values, copy._values, _values.Length);
            return copy;
        }

        /// <summary>Valeur au rang i de <see cref="LevelAttributes.All"/>.</summary>
        internal double At(int index) => _values[index];

        internal void SetAt(int index, double value) => _values[index] = value;
    }
}
