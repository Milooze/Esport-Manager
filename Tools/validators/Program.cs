using System;
using System.IO;
using EM.Data.Validation;

namespace EM.Validators
{
    /// <summary>
    /// Exécutable de validation de Data/ (ADR-038, ADR-039, ADR-046) : tout est dans <see cref="ValidatorCli"/>, testé dans
    /// SimHarness. Usage : dotnet run --project Tools/validators -- --help.
    /// </summary>
    internal static class Program
    {
        private static int Main(string[] args) => ValidatorCli.Run(args, Directory.GetCurrentDirectory(), Console.Out, Console.Error);
    }
}
