public sealed record VideoInfo(
    string Title,
    string Author,
    TimeSpan? Duration,
    string ThumbnailUrl,
    string VideoUrl,
    string AudioUrl);
