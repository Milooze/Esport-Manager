using System;

namespace EM.Ingestion
{
    /// <summary>Arrêt propre de l'outil : le message ne contient jamais le contact.</summary>
    public sealed class IngestionException : Exception
    {
        public IngestionException(string message) : base(message) { }
    }
}
