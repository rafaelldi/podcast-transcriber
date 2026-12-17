# podcast-transcriber

## Start Whisper with Podman Compose

From the repository root:

```sh
podman compose up -d
```

On first startup, Whisper downloads the multilingual `small` model into a
named volume. It runs on CPU, detects the audio language automatically, and
uses FFmpeg to convert uploads to WAV. Check that the server is ready:

```sh
curl --fail http://127.0.0.1:8000/health
```

## Run the console application

With Whisper running, start the utility from the repository root:

```sh
dotnet run --project transcriber
```

Select a podcast and an episode in the terminal. The utility sends audio to
`http://127.0.0.1:8000/inference`. Set `WHISPER_URL` to override the endpoint.
The catalog, downloaded audio, and transcripts are stored under `./data`
by default. The utility saves the text and timestamps together in
`transcript.json` and reuses it on later runs. Click a timestamp to play from that
point. The page highlights the current segment during playback. It includes a
copy of the audio so it still works when the browser can open only `index.html`.

Select the same episode again to retry a failed transcription or add timestamps
to an episode that only has `transcript.txt`. The utility uses the saved audio
and preserves the existing text file.

Run `podman compose down` to stop Whisper while keeping the model cache.
