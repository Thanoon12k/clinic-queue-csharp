using System.Text.Json;

using System.Text.Json.Serialization;
namespace ClinicQueue.Core;

public sealed class QueueFile(string path)
{
    private readonly string _path = Path.GetFullPath(path);

    public QueueState Load()
    {
        try
        {
            using var file = File.OpenRead(_path);
            if (file.Length > 4096) throw new InvalidDataException("Invalid queue file size.");
            using var document = JsonDocument.Parse(file);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object ||
                !root.TryGetProperty("SchemaVersion", out _) ||
                !root.TryGetProperty("LastIssued", out _) ||
                !root.TryGetProperty("Completed", out _) ||
                !root.TryGetProperty("Active", out _))
                throw new InvalidDataException("Queue fields missing.");

            var stored = root.Deserialize(QueueJsonContext.Default.StoredQueue);
            if (stored is null || stored.SchemaVersion != 1)
                throw new InvalidDataException("Unsupported queue file.");
            var state = new QueueState(stored.LastIssued, stored.Completed, stored.Active);
            return state.IsValid ? state : throw new InvalidDataException("Invalid queue state.");
        }
        catch (FileNotFoundException) { return new(); }
        catch (DirectoryNotFoundException) { return new(); }
        catch (JsonException error) { throw new InvalidDataException("Invalid queue JSON.", error); }
    }

    public void Save(QueueState state)
    {
        if (!state.IsValid) throw new InvalidDataException("Invalid queue state.");
        var dir = Path.GetDirectoryName(_path)!;
        Directory.CreateDirectory(dir);
        var stage = Path.Combine(dir, $".queue-{Guid.NewGuid():N}.tmp");
        try
        {
            using (var stream = new FileStream(stage, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(stream, new StoredQueue(1, state.LastIssued, state.Completed, state.Active), QueueJsonContext.Default.StoredQueue);
                stream.Flush(flushToDisk: true);
            }
            File.Move(stage, _path, overwrite: true);
        }
        finally
        {
            try { File.Delete(stage); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}

internal sealed record StoredQueue(int SchemaVersion, int LastIssued, int Completed, int? Active);

[JsonSerializable(typeof(StoredQueue))]
internal sealed partial class QueueJsonContext : JsonSerializerContext { }
