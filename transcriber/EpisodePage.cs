using System.Net;

namespace Transcriber;

internal static class EpisodePage
{
    internal static async Task<string> WriteAsync(string title, string audioPath, string transcriptPath)
    {
        var directory = Path.GetDirectoryName(audioPath)!;
        var pagePath = Path.Combine(directory, "index.html");
        var audioSource = Uri.EscapeDataString(Path.GetFileName(audioPath));
        var encodedTitle = WebUtility.HtmlEncode(title);
        var transcript = WebUtility.HtmlEncode(await File.ReadAllTextAsync(transcriptPath));
        var html = $$"""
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
                .transcript { white-space: pre-wrap; overflow-wrap: anywhere; }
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
                <audio controls preload="metadata" src="{{audioSource}}"></audio>
              </footer>
            </body>
            </html>
            """;

        var temporaryPath = Path.Combine(directory, Path.GetRandomFileName());
        try
        {
            await File.WriteAllTextAsync(temporaryPath, html);
            File.Move(temporaryPath, pagePath, overwrite: true);
            return pagePath;
        }
        finally
        {
            File.Delete(temporaryPath);
        }
    }
}
