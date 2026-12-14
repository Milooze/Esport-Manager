using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace EM.Ingestion
{
    internal static class Program
    {
        private static async Task<int> Main(string[] args)
        {
            // Accents lisibles aussi quand la sortie est redirigée (sans BOM).
            Console.OutputEncoding = new UTF8Encoding(false);
            using var cts = new CancellationTokenSource();
            Console.CancelKeyPress += (_, e) => { e.Cancel = true; cts.Cancel(); };
            try
            {
                return await Cli.RunDefaultAsync(args, FindRoot, Console.Out, Console.Error, cts.Token);
            }
            catch (OperationCanceledException)
            {
                Console.Error.WriteLine("Interrompu.");
                return 1;
            }
        }

        /// <summary>Remonte depuis le dossier courant jusqu'au dossier qui contient PROMPT_MAITRE.md.</summary>
        private static string FindRoot()
        {
            var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
            while (dir != null)
            {
                if (File.Exists(Path.Combine(dir.FullName, "PROMPT_MAITRE.md"))) return dir.FullName;
                dir = dir.Parent;
            }
            return null;
        }
    }
}
