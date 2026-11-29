namespace EM.Editor
{
    /// <summary>
    /// Repère de l'assembly EM.Editor (outils de l'éditeur, plateforme Editor seulement).
    /// Unity ne compile pas une Assembly Definition sans script : ce fichier la fait exister en attendant.
    /// Dans cet espace de noms, « Editor » désigne EM.Editor : écrire UnityEditor.Editor en entier pour un inspecteur.
    /// </summary>
    internal static class EditorAssembly
    {
    }
}
