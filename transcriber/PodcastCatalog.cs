using System.Text.Json;

namespace Transcriber;

internal static class PodcastCatalog
{
    private const string FileName = "podcasts.json";
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    internal static Dictionary<string, string?> Load(string directory)
    {
        Directory.CreateDirectory(directory);

        try
        {
            var json = File.ReadAllText(Path.Combine(directory, FileName));
            return JsonSerializer.Deserialize<Dictionary<string, string?>>(json)
                ?? throw new JsonException("Expected a JSON object.");
        }
        catch (FileNotFoundException)
        {
            var podcasts = new Dictionary<string, string?>();
            Save(directory, podcasts);
            return podcasts;
        }
    }

    internal static void Save(string directory, Dictionary<string, string?> podcasts)
    {
        var temporaryPath = Path.Combine(directory, Path.GetRandomFileName());
        try
        {
            var json = JsonSerializer.Serialize(podcasts, JsonOptions);
            File.WriteAllText(temporaryPath, json);
            File.Move(temporaryPath, Path.Combine(directory, FileName), overwrite: true);
        }
        finally
        {
            File.Delete(temporaryPath);
        }
    }
}
