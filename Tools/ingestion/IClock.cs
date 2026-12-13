using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace EM.Ingestion
{
    /// <summary>Heure et attente injectables : les tests ne dorment pas.</summary>
    public interface IClock
    {
        DateTimeOffset UtcNow { get; }

        /// <summary>Heure locale de la machine (pour le jour de consultation, ADR-043).</summary>
        DateTimeOffset LocalNow { get; }

        Task DelayAsync(TimeSpan duration, CancellationToken cancellationToken);
    }

    public sealed class SystemClock : IClock
    {
        public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
        public DateTimeOffset LocalNow => DateTimeOffset.Now;

        public Task DelayAsync(TimeSpan duration, CancellationToken cancellationToken) =>
            Task.Delay(duration, cancellationToken);
    }

    /// <summary>Horodatage de la dernière requête, gardé dans un fichier du cache pour tenir la cadence entre deux exécutions.</summary>
    public sealed class CadenceState
    {
        private readonly string _path;

        public CadenceState(string path) { _path = path; }

        public DateTimeOffset? Read()
        {
            try
            {
                if (!File.Exists(_path)) return null;
                string text = File.ReadAllText(_path, Encoding.UTF8).Trim();
                if (DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTimeOffset value))
                    return value;
                return null;
            }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
        }

        public void Write(DateTimeOffset value)
        {
            try
            {
                string dir = Path.GetDirectoryName(_path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(_path, value.UtcDateTime.ToString("O", CultureInfo.InvariantCulture) + "\n", new UTF8Encoding(false));
            }
            catch (IOException ex) { throw new IngestionException("Arrêt : écriture de l'état de cadence impossible (" + ex.GetType().Name + ")."); }
            catch (UnauthorizedAccessException ex) { throw new IngestionException("Arrêt : écriture de l'état de cadence impossible (" + ex.GetType().Name + ")."); }
        }
    }

    /// <summary>Verrou exclusif : une seule instance de l'outil à la fois (une seule IP, aucune parallélisation).</summary>
    public sealed class RunLock : IDisposable
    {
        private readonly FileStream _stream;

        private RunLock(FileStream stream) { _stream = stream; }

        public static RunLock Acquire(string path)
        {
            try
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                return new RunLock(new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None));
            }
            catch (IOException)
            {
                throw new IngestionException("Arrêt : une autre exécution de l'outil est en cours (verrou du cache pris). Aucune requête envoyée ; attends sa fin.");
            }
            catch (UnauthorizedAccessException)
            {
                throw new IngestionException("Arrêt : verrou du cache inaccessible. Aucune requête envoyée.");
            }
        }

        public void Dispose() => _stream.Dispose();
    }

    /// <summary>Impose au moins <see cref="MinimumInterval"/> entre deux requêtes, même entre deux exécutions (ADR-024). Aucune parallélisation.</summary>
    public sealed class RequestThrottle
    {
        public static readonly TimeSpan MinimumInterval = TimeSpan.FromSeconds(2);

        private readonly IClock _clock;
        private readonly CadenceState _state;
        private DateTimeOffset? _lastRequest;

        public RequestThrottle(IClock clock, CadenceState state = null)
        {
            _clock = clock;
            _state = state;
            _lastRequest = state?.Read();
        }

        public async Task WaitTurnAsync(CancellationToken cancellationToken)
        {
            if (_lastRequest.HasValue)
            {
                TimeSpan remaining = MinimumInterval - (_clock.UtcNow - _lastRequest.Value);
                if (remaining > MinimumInterval) remaining = MinimumInterval; // état dans le futur (horloge reculée)
                if (remaining > TimeSpan.Zero)
                    await _clock.DelayAsync(remaining, cancellationToken).ConfigureAwait(false);
            }
            _lastRequest = _clock.UtcNow;
            _state?.Write(_lastRequest.Value);
        }
    }
}
