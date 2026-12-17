using System.Net.Http.Headers;
using System.Text.Json;

namespace Transcriber;

internal sealed record TranscriptSegment(double Start, double End, string Text);

internal sealed record EpisodeTranscript(string Text, TranscriptSegment[] Segments);

internal static class EpisodeTranscriber
{
    private static readonly HttpClient Client = new() { Timeout = Timeout.InfiniteTimeSpan };

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true
    };

    internal static async Task<(string FilePath, EpisodeTranscript Transcript, bool Transcribed)> TranscribeAsync(
        string audioPath)
    {
        var directory = Path.GetDirectoryName(audioPath)!;
        var transcriptPath = Path.Combine(directory, "transcript.json");
        if (File.Exists(transcriptPath))
            return (transcriptPath, ParseTranscript(await File.ReadAllTextAsync(transcriptPath)), false);

        var json = await RequestTranscriptAsync(audioPath);
        var transcript = ParseTranscript(json);
        var transcribed = await SaveIfMissingAsync(transcriptPath, json);
        if (!transcribed)
            transcript = ParseTranscript(await File.ReadAllTextAsync(transcriptPath));

        return (transcriptPath, transcript, transcribed);
    }

    private static async Task<string> RequestTranscriptAsync(string audioPath)
    {
        var url = Environment.GetEnvironmentVariable("WHISPER_URL") ?? "http://127.0.0.1:8000/inference";
        if (!Uri.TryCreate(url, UriKind.Absolute, out var endpoint) || !UriUtilities.IsHttpUrl(endpoint))
            throw new InvalidDataException("WHISPER_URL must be an absolute HTTP or HTTPS URL.");

        await using var audio = File.OpenRead(audioPath);
        using var fileContent = new StreamContent(audio);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        using var content = new MultipartFormDataContent();
        content.Add(fileContent, "file", Path.GetFileName(audioPath));
        content.Add(new StringContent("verbose_json"), "response_format");
        content.Add(new StringContent("false"), "no_timestamps");
        content.Add(new StringContent("false"), "token_timestamps");
        using var response = await Client.PostAsync(endpoint, content);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync();
    }

    private static EpisodeTranscript ParseTranscript(string json)
    {
        EpisodeTranscript? transcript;
        try
        {
            transcript = JsonSerializer.Deserialize<EpisodeTranscript>(json, JsonOptions);
        }
        catch (JsonException error)
        {
            throw new InvalidDataException("Expected a verbose JSON transcript with segment timestamps.", error);
        }

        if (transcript is null || transcript.Segments.Any(HasInvalidTimestamps))
            throw new InvalidDataException("The transcript contains missing or invalid segment timestamps.");

        return transcript;
    }

    private static bool HasInvalidTimestamps(TranscriptSegment? segment) =>
        segment is null || !double.IsFinite(segment.Start) || !double.IsFinite(segment.End)
        || segment.Start < 0 || segment.End < segment.Start || segment.End >= TimeSpan.MaxValue.TotalSeconds;

    private static async Task<bool> SaveIfMissingAsync(string path, string content)
    {
        var temporaryPath = Path.Combine(Path.GetDirectoryName(path)!, Path.GetRandomFileName());
        try
        {
            await File.WriteAllTextAsync(temporaryPath, content);
            File.Move(temporaryPath, path);
            return true;
        }
        catch (IOException) when (File.Exists(path))
        {
            return false;
        }
        finally
        {
            File.Delete(temporaryPath);
        }
    }
}
