using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace Transcriber;

internal static class EpisodePage
{
    internal static async Task<string> WriteAsync(string title, string audioPath,
        IReadOnlyList<TranscriptSegment> segments)
    {
        var directory = Path.GetDirectoryName(audioPath)!;
        var pagePath = Path.Combine(directory, "index.html");
        var audioSource = Uri.EscapeDataString(Path.GetFileName(audioPath));
        var encodedTitle = WebUtility.HtmlEncode(title);
        var transcript = string.Join('\n', segments
            .Where(segment => !string.IsNullOrWhiteSpace(segment.Text))
            .Select(segment => RenderSegment(segment, audioSource)));
        var beforeAudio = $$"""
            <!doctype html>
            <html>
            <head>
              <meta charset="utf-8">
              <meta name="viewport" content="width=device-width, initial-scale=1">
              <title>{{encodedTitle}}</title>
              <style>
                :root { color-scheme: light dark; }
                body {
                  margin: 0;
                  height: 100dvh;
                  display: grid;
                  grid-template-rows: minmax(0, 1fr) auto;
                  font: 1.125rem/1.65 system-ui, sans-serif;
                }
                main { overflow: auto; padding: 1.5rem 1rem; }
                article, audio { width: 100%; max-width: 72ch; margin-inline: auto; }
                h1 { line-height: 1.2; margin-block: 0 1.25rem; }
                .segment {
                  display: grid;
                  grid-template-columns: max-content minmax(0, 1fr);
                  align-items: baseline;
                  gap: .75rem;
                  margin: 0 0 .25rem;
                  padding: .3rem .5rem;
                  border-radius: .35rem;
                  overflow-wrap: anywhere;
                }
                .segment[aria-current="true"] { background: color-mix(in srgb, Highlight 20%, Canvas); }
                .timestamp {
                  min-width: 5ch;
                  padding: 0 .3em;
                  border: 1px solid GrayText;
                  border-radius: .3em;
                  background: Canvas;
                  color: LinkText;
                  font: .85em/1.6 system-ui, sans-serif;
                  font-variant-numeric: tabular-nums;
                  text-align: center;
                  text-decoration: none;
                }
                footer { padding: .75rem 1rem; border-top: 1px solid GrayText; }
                audio { display: block; }
              </style>
            </head>
            <body>
              <main tabindex="0">
                <article>
                  <h1>{{encodedTitle}}</h1>
                  <div class="transcript">{{transcript}}</div>
                </article>
              </main>
              <footer>
                <audio controls preload="metadata">
                  <source src="{{audioSource}}">
                  <source id="embedded-audio" src="data:{{GetContentType(audioPath)}};base64,
            """;
        var afterAudio = $$"""
            ">
                </audio>
                <p id="audio-error" role="status" hidden>Unable to play audio. <a href="{{audioSource}}">Open the audio file</a>.</p>
              </footer>
              <script>
                const audio = document.querySelector('audio');
                const audioError = document.getElementById('audio-error');
                const segments = Array.from(document.querySelectorAll('.segment'), row => ({
                  row,
                  start: Number(row.dataset.start),
                  end: Number(row.dataset.end)
                })).reverse();
                let currentSegment;

                function updateCurrentSegment() {
                  const time = audio.currentTime;
                  const nextSegment = audio.ended ? undefined : segments.find(
                    segment => segment.start <= time && time < segment.end
                  );
                  if (nextSegment === currentSegment) return;
                  currentSegment?.row.removeAttribute('aria-current');
                  nextSegment?.row.setAttribute('aria-current', 'true');
                  currentSegment = nextSegment;
                }

                for (const segment of segments) {
                  segment.row.querySelector('a').addEventListener('click', event => {
                    if (audio.error || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
                    event.preventDefault();
                    audio.currentTime = segment.start;
                    audio.play().catch(error => {
                      if (error.name !== 'AbortError') audioError.hidden = false;
                    });
                    updateCurrentSegment();
                  });
                }

                const showAudioError = () => { audioError.hidden = false; };
                document.getElementById('embedded-audio').addEventListener('error', showAudioError);
                audio.addEventListener('error', showAudioError);
                audio.addEventListener('playing', () => { audioError.hidden = true; });
                audioError.hidden = !audio.error && audio.networkState !== audio.NETWORK_NO_SOURCE;
                for (const event of ['loadedmetadata', 'timeupdate', 'seeking', 'ended']) {
                  audio.addEventListener(event, updateCurrentSegment);
                }
                updateCurrentSegment();
              </script>
            </body>
            </html>
            """;

        var temporaryPath = Path.Combine(directory, Path.GetRandomFileName());
        try
        {
            await using (var page = File.Create(temporaryPath))
            {
                await page.WriteAsync(Encoding.UTF8.GetBytes(beforeAudio));
                using var transform = new ToBase64Transform();
                await using (var base64 = new CryptoStream(page, transform, CryptoStreamMode.Write, leaveOpen: true))
                await using (var audio = File.OpenRead(audioPath))
                    await audio.CopyToAsync(base64);
                await page.WriteAsync(Encoding.UTF8.GetBytes(afterAudio));
            }

            File.Move(temporaryPath, pagePath, overwrite: true);
            return pagePath;
        }
        finally
        {
            File.Delete(temporaryPath);
        }
    }

    private static string GetContentType(string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".mp3" => "audio/mpeg",
        ".m4a" or ".mp4" => "audio/mp4",
        ".aac" => "audio/aac",
        ".ogg" or ".oga" or ".opus" => "audio/ogg",
        ".wav" => "audio/wav",
        ".flac" => "audio/flac",
        ".webm" => "audio/webm",
        _ => "application/octet-stream"
    };

    private static string RenderSegment(TranscriptSegment segment, string audioSource)
    {
        var time = TimeSpan.FromSeconds(Math.Floor(segment.Start));
        var timestamp = time.TotalHours >= 1
            ? $"{(int)time.TotalHours}:{time.Minutes:D2}:{time.Seconds:D2}"
            : $"{time.Minutes:D2}:{time.Seconds:D2}";
        var text = WebUtility.HtmlEncode(segment.Text.Trim());
        return string.Create(CultureInfo.InvariantCulture, $"""
            <p class="segment" data-start="{segment.Start}" data-end="{segment.End}">
              <a class="timestamp" href="{audioSource}#t={segment.Start}">{timestamp}</a>
              <span>{text}</span>
            </p>
            """);
    }
}
