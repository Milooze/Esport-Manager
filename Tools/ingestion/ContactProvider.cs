using System;

namespace EM.Ingestion
{
    /// <summary>
    /// Lit le contact du User-Agent dans EM_LIQUIPEDIA_CONTACT (ADR-026). La valeur n'est jamais affichée ni écrite.
    /// </summary>
    public static class ContactProvider
    {
        public const string VariableName = "EM_LIQUIPEDIA_CONTACT";
        private const int MaxLength = 200;

        public static string Read(Func<string, string> getVariable)
        {
            string value = getVariable(VariableName);
            if (string.IsNullOrWhiteSpace(value))
                throw new IngestionException(
                    "La variable d'environnement " + VariableName + " est absente ou vide ; l'outil refuse de démarrer.\n" +
                    "Définis-la dans l'onglet du Terminal qui lance l'outil, pour cette seule session, par exemple :\n" +
                    "  PowerShell : $env:" + VariableName + " = '<ton contact>'\n" +
                    "  Bash       : export " + VariableName + "='<ton contact>'\n" +
                    "Ne l'écris dans aucun fichier du dépôt.");
            value = value.Trim();
            foreach (char c in value)
                if (c < ' ' || c > '~')
                    throw new IngestionException("La variable " + VariableName + " contient un caractère de contrôle ou hors ASCII imprimable (un en-tête HTTP les refuse) ; refus.");
            if (value.Length > MaxLength)
                throw new IngestionException("La variable " + VariableName + " dépasse " + MaxLength + " caractères ; refus.");
            return value;
        }

        public static string UserAgent(string contact) => "EsportManager/0.1 (" + contact + ")";
    }
}
