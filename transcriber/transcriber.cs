#:property PublishAot=false

using System.Text.Json;

var dataDirectory = Path.GetFullPath("data");
var catalogPath = Path.Combine(dataDirectory, "podcasts.json");

try
{
    var name = ReadPodcastName();
    var podcasts = LoadCatalog(catalogPath, dataDirectory);

    if (name is null || podcasts.Keys.Contains(name, StringComparer.OrdinalIgnoreCase))
        return 0;

    var feed = ReadRssFeedUrl();
    if (feed is null) return 0;

    podcasts.Add(name, feed);
    SaveCatalog(catalogPath, dataDirectory, podcasts);
    return 0;
}
catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
{
    Console.Error.WriteLine($"Could not access the podcast catalog: {error.Message}");
    return 1;
}

static string? ReadPodcastName()
{
    while (true)
    {
        Console.WriteLine("Which podcast would you like to work with?");
        var name = Console.ReadLine()?.Trim();
        if (name is not "") return name;
    }
}

static Dictionary<string, string?> LoadCatalog(string path, string directory)
{
    Directory.CreateDirectory(directory);

    Dictionary<string, string?> podcasts;
    try
    {
        var catalogJson = File.ReadAllText(path);
        podcasts = JsonSerializer.Deserialize<Dictionary<string, string?>>(catalogJson)
            ?? throw new JsonException("Expected a JSON object.");
    }
    catch (FileNotFoundException)
    {
        podcasts = new Dictionary<string, string?>();
        SaveCatalog(path, directory, podcasts);
    }

    return podcasts;
}

static string? ReadRssFeedUrl()
{
    while (true)
    {
        Console.WriteLine("What is the RSS feed URL for this podcast?");
        var feed = Console.ReadLine()?.Trim();
        if (feed is null) return null;

        if (Uri.TryCreate(feed, UriKind.Absolute, out var url)
            && (url.Scheme == Uri.UriSchemeHttp || url.Scheme == Uri.UriSchemeHttps))
            return feed;

        Console.WriteLine("Enter an absolute HTTP or HTTPS URL.");
    }
}

static void SaveCatalog(string path, string directory, Dictionary<string, string?> podcasts)
{
    var temporaryPath = Path.Combine(directory, Path.GetRandomFileName());
    try
    {
        var json = JsonSerializer.Serialize(podcasts, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(temporaryPath, json);
        File.Move(temporaryPath, path, overwrite: true);
    }
    finally
    {
        File.Delete(temporaryPath);
    }
}
