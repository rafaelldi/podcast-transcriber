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
The catalog, downloaded audio, and `transcript.txt` are stored under `./data`
by default. Select the same episode again to retry a failed transcription
using the saved audio. The utility reuses an existing transcript.

Run `podman compose down` to stop Whisper while keeping the model cache.
