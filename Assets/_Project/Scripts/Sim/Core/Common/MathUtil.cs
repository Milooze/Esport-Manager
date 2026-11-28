namespace EM.Sim.Core.Common
{
    public static class MathUtil
    {
        /// <summary>Ramène une valeur dans [0, 1].</summary>
        public static double Clamp01(double value) => value < 0 ? 0 : (value > 1 ? 1 : value);
    }
}
