using System.Xml;
using System.Xml.Linq;

namespace Transcriber;

internal sealed record PodcastEpisode(string Title, Uri AudioUrl, string? MediaType);

internal static class PodcastFeed
{
    internal static async Task<PodcastEpisode> FindEpisodeAsync(HttpClient client, Uri feedUrl, string query)
    {
        using var response = await client.GetAsync(feedUrl, HttpCompletionOption.ResponseHeadersRead);
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync();
        using var reader = XmlReader.Create(stream, new XmlReaderSettings { Async = true });
        var feed = await XDocument.LoadAsync(reader, LoadOptions.None, CancellationToken.None);
        var baseUrl = response.RequestMessage?.RequestUri ?? feedUrl;

        return FindEpisode(feed, baseUrl, query);
    }

    internal static bool IsHttpUrl(Uri url) => url.Scheme == Uri.UriSchemeHttp || url.Scheme == Uri.UriSchemeHttps;

    private static PodcastEpisode FindEpisode(XDocument feed, Uri baseUrl, string query)
    {
        var rssNamespace = feed.Root?.Name.Namespace ?? XNamespace.None;
        var channel = feed.Root?.Element(rssNamespace + "channel")
            ?? throw new InvalidDataException("The RSS feed does not contain a channel.");
        var titleName = rssNamespace + "title";
        var episode = channel.Elements(rssNamespace + "item")
            .FirstOrDefault(item => item.Element(titleName)?.Value.Contains(query, StringComparison.OrdinalIgnoreCase) == true)
            ?? throw new InvalidDataException($"No episode title contains '{query}'.");

        var title = episode.Element(titleName)!.Value;
        var enclosure = episode.Element(rssNamespace + "enclosure");
        var enclosureUrl = (string?)enclosure?.Attribute("url");
        if (string.IsNullOrWhiteSpace(enclosureUrl)
            || !Uri.TryCreate(baseUrl, enclosureUrl, out var audioUrl) || !IsHttpUrl(audioUrl))
            throw new InvalidDataException($"The episode '{title}' does not have a valid audio URL.");

        return new PodcastEpisode(title, audioUrl, (string?)enclosure?.Attribute("type"));
    }
}
