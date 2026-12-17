namespace Transcriber;

internal static class UriUtilities
{
    internal static bool IsHttpUrl(Uri url) => url.Scheme == Uri.UriSchemeHttp || url.Scheme == Uri.UriSchemeHttps;
}
