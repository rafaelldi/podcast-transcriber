using System.Net.Http.Headers;

namespace Transcriber;

internal static class EpisodeTranscriber
{
    internal static async Task<(string FilePath, bool Transcribed)> TranscribeAsync(string audioPath)
    {
        var directory = Path.GetDirectoryName(audioPath)!;
        var transcriptPath = Path.Combine(directory, "transcript.txt");
        if (File.Exists(transcriptPath))
            return (transcriptPath, false);

        var url = Environment.GetEnvironmentVariable("WHISPER_URL") ?? "http://127.0.0.1:8000/inference";
        if (!Uri.TryCreate(url, UriKind.Absolute, out var endpoint) || !UriUtilities.IsHttpUrl(endpoint))
            throw new InvalidDataException("WHISPER_URL must be an absolute HTTP or HTTPS URL.");

        using var client = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
        await using var audio = File.OpenRead(audioPath);
        using var fileContent = new StreamContent(audio);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        using var content = new MultipartFormDataContent();
        content.Add(fileContent, "file", Path.GetFileName(audioPath));
        content.Add(new StringContent("text"), "response_format");
        using var response = await client.PostAsync(endpoint, content);
        response.EnsureSuccessStatusCode();

        var temporaryPath = Path.Combine(directory, Path.GetRandomFileName());
        try
        {
            await File.WriteAllTextAsync(temporaryPath, await response.Content.ReadAsStringAsync());
            File.Move(temporaryPath, transcriptPath, overwrite: true);
            return (transcriptPath, true);
        }
        finally
        {
            File.Delete(temporaryPath);
        }
    }
}
