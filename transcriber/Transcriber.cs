using System.Text.Json;

var dataDirectory = Path.GetFullPath("data");
var catalogPath = Path.Combine(dataDirectory, "podcasts.json");

try
{
    var podcasts = LoadCatalog(catalogPath, dataDirectory);
    var podcastNames = podcasts.Keys.ToArray();
    if (ReadPodcastSelection(podcastNames) is not { } selection)
        return 0;

    if (selection != 0)
    {
        Console.WriteLine($"Selected podcast: {podcastNames[selection - 1]}");
        return 0;
    }

    var name = ReadPodcastName(podcasts);
    if (name is null) return 0;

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

static int? ReadPodcastSelection(IReadOnlyList<string> podcastNames)
{
    Console.WriteLine("Which podcast would you like to work with?");
    Console.WriteLine("0. Enter a new podcast");
    for (var index = 0; index < podcastNames.Count; index++)
    {
        Console.WriteLine($"{index + 1}. {podcastNames[index]}");
    }

    while (true)
    {
        Console.WriteLine("Enter the podcast number:");
        var input = Console.ReadLine();
        if (input is null) return null;

        if (int.TryParse(input, out var selection) && selection >= 0 && selection <= podcastNames.Count)
            return selection;

        Console.WriteLine($"Enter a number from 0 to {podcastNames.Count}.");
    }
}

static string? ReadPodcastName(Dictionary<string, string?> podcasts)
{
    while (true)
    {
        Console.WriteLine("What is the name of the new podcast?");
        var name = Console.ReadLine()?.Trim();
        if (name is null) return null;
        if (name.Length == 0) continue;

        if (!podcasts.Keys.Contains(name, StringComparer.OrdinalIgnoreCase))
            return name;

        Console.WriteLine("A podcast with that name is already in the catalog.");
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
