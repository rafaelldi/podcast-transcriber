using System.Text.Json;
using System.Xml;
using Transcriber;

if (args.Length > 1 || (args.Length == 1 && string.IsNullOrWhiteSpace(args[0])))
{
    Console.Error.WriteLine("Run Transcriber with an optional path to the data directory (default: ./data).");
    return 1;
}

string dataDirectory;
string? name;
string? feed;
try
{
    dataDirectory = Path.GetFullPath(args.Length == 0 ? "data" : args[0]);
    var podcasts = PodcastCatalog.Load(dataDirectory);
    var podcastNames = podcasts.Keys.ToArray();
    if (ReadPodcastSelection(podcastNames) is not { } selection)
        return 0;

    if (selection == 0)
    {
        name = ReadPodcastName(podcasts);
        if (name is null) return 0;

        feed = ReadRssFeedUrl();
        if (feed is null) return 0;

        podcasts.Add(name, feed);
        PodcastCatalog.Save(dataDirectory, podcasts);
    }
    else
    {
        name = podcastNames[selection - 1];
        feed = podcasts[name];
    }
}
catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
{
    Console.Error.WriteLine($"Could not access the podcast catalog: {error.Message}");
    return 1;
}

Console.WriteLine($"Selected podcast: {name}");
var episodeQuery = ReadEpisodeQuery();
if (episodeQuery is null) return 0;

if (!Uri.TryCreate(feed, UriKind.Absolute, out var feedUrl) || !UriUtilities.IsHttpUrl(feedUrl))
{
    Console.Error.WriteLine($"The RSS feed URL for '{name}' must be an absolute HTTP or HTTPS URL.");
    return 1;
}

return await ProcessEpisodeAsync(feedUrl, episodeQuery, name, dataDirectory);

static string? ReadEpisodeQuery()
{
    while (true)
    {
        Console.WriteLine("Which episode would you like to download? Enter all or part of its title:");
        var title = Console.ReadLine()?.Trim();
        if (title is null || title.Length > 0) return title;
    }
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

static string? ReadRssFeedUrl()
{
    while (true)
    {
        Console.WriteLine("What is the RSS feed URL for this podcast?");
        var feed = Console.ReadLine()?.Trim();
        if (feed is null) return null;

        if (Uri.TryCreate(feed, UriKind.Absolute, out var url) && UriUtilities.IsHttpUrl(url))
            return feed;

        Console.WriteLine("Enter an absolute HTTP or HTTPS URL.");
    }
}

static async Task<int> ProcessEpisodeAsync(Uri feedUri, string query, string podcastName, string storageDirectory)
{
    var step = "1/4 RSS feed";
    try
    {
        using var client = new HttpClient();
        Console.WriteLine(FormatProgress(step, "Searching for the episode..."));
        var episode = await PodcastFeed.FindEpisodeAsync(client, feedUri, query);
        Console.WriteLine(FormatProgress(step, $"Found episode: {episode.Title}"));

        step = "2/4 Audio download";
        Console.WriteLine(FormatProgress(step, "Checking for saved audio and downloading if needed..."));
        var (filePath, downloaded) = await EpisodeDownloader.DownloadEpisodeAsync(client, episode, podcastName,
            storageDirectory);
        Console.WriteLine(FormatProgress(step,
            downloaded ? $"Downloaded episode to: {filePath}" : $"Using existing audio: {filePath}"));

        step = "3/4 Transcription";
        Console.WriteLine(FormatProgress(step, "Checking for a saved transcript with timestamps and transcribing if needed..."));
        var (transcriptPath, transcript, transcribed) = await EpisodeTranscriber.TranscribeAsync(filePath);
        Console.WriteLine(FormatProgress(step,
            transcribed ? $"Saved transcript to: {transcriptPath}" : $"Using existing transcript: {transcriptPath}"));

        step = "4/4 Episode page";
        var pagePath = await EpisodePage.WriteAsync(episode.Title, filePath, transcript.Segments);
        Console.WriteLine(FormatProgress(step, $"Open in a browser: {pagePath}"));
        return 0;
    }
    catch (Exception error) when (error is HttpRequestException or IOException or UnauthorizedAccessException
        or XmlException or InvalidDataException or OperationCanceledException)
    {
        Console.Error.WriteLine(FormatProgress(step, $"Failed: {error.Message}"));
        return 1;
    }

    static string FormatProgress(string step, string message) => $"[{DateTime.Now:HH:mm:ss}] [{step}] {message}";
}
