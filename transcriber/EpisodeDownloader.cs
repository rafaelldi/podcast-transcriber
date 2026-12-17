namespace Transcriber;

internal static class EpisodeDownloader
{
    internal static async Task<(string FilePath, bool Downloaded)> DownloadEpisodeAsync(
        HttpClient client, PodcastEpisode episode, string podcastName, string dataDirectory)
    {
        var directory = Path.Combine(dataDirectory, SafeFileName(podcastName, "Podcast"), SafeFileName(episode.Title, "Episode"));
        if (Directory.Exists(directory))
        {
            var existingAudioPath = Directory.EnumerateFiles(directory, "audio*")
                .FirstOrDefault(path => Path.GetFileNameWithoutExtension(path) == "audio");
            if (existingAudioPath is not null)
                return (existingAudioPath, false);
        }

        using var response = await client.GetAsync(episode.AudioUrl, HttpCompletionOption.ResponseHeadersRead);
        response.EnsureSuccessStatusCode();

        var mediaType = response.Content.Headers.ContentType?.MediaType;
        var audioPath = response.RequestMessage?.RequestUri?.AbsolutePath ?? episode.AudioUrl.AbsolutePath;
        var extension = GetAudioExtension(mediaType) ?? GetAudioExtension(episode.MediaType) ?? Path.GetExtension(audioPath);
        var fileName = "audio" + extension;

        var filePath = await SaveAudioAsync(response.Content, directory, fileName);
        return (filePath, true);
    }

    private static async Task<string> SaveAudioAsync(HttpContent content, string directory, string fileName)
    {
        Directory.CreateDirectory(directory);
        var filePath = Path.Combine(directory, fileName);
        var temporaryPath = Path.Combine(directory, Path.GetRandomFileName());

        try
        {
            await using (var file = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                await content.CopyToAsync(file);
            }

            File.Move(temporaryPath, filePath, overwrite: true);
            return filePath;
        }
        finally
        {
            File.Delete(temporaryPath);
        }
    }

    private static string? GetAudioExtension(string? mediaType) => mediaType?.ToLowerInvariant() switch
    {
        "audio/mpeg" => ".mp3",
        "audio/mp4" or "audio/x-m4a" => ".m4a",
        "audio/aac" => ".aac",
        "audio/ogg" => ".ogg",
        "audio/opus" => ".opus",
        "audio/wav" or "audio/x-wav" => ".wav",
        "audio/flac" or "audio/x-flac" => ".flac",
        _ => null
    };

    private static string SafeFileName(string name, string fallback)
    {
        const string invalidCharacters = "<>:\"/\\|?*";
        var safeName = string.Concat(name.Select(character =>
            char.IsControl(character) || invalidCharacters.Contains(character) ? '_' : character)).Trim().TrimEnd('.', ' ');
        return safeName.Length > 0 ? safeName : fallback;
    }
}
