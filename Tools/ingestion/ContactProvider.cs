using System;

namespace EM.Ingestion
{
    /// <summary>
    /// Lit le contact du User-Agent dans EM_LIQUIPEDIA_CONTACT (ADR-026, amendé par l'ADR-048 : l'agent la passe au début
    /// d'une seule commande réseau, après l'accord de l'utilisateur). Seules les commandes réseau la lisent. La valeur n'est
    /// jamais affichée ni écrite.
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
                    "La variable d'environnement " + VariableName + " est absente ou vide ; cette commande réseau refuse de démarrer.\n" +
                    "Passe-la au début de cette seule commande, lancée par l'outil Bash, après l'accord de l'utilisateur (ADR-048) :\n" +
                    "  " + VariableName + "='<contact>' dotnet run --project Tools/ingestion -- <commande>\n" +
                    "Jamais d'export, jamais tapée dans un onglet du Terminal ni dans un autre shell interactif (leur historique peut\n" +
                    "s'écrire dans un fichier), jamais écrite dans un fichier.");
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
