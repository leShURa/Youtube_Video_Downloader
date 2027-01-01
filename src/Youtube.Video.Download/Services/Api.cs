using YoutubeExplode;
using YoutubeExplode.Videos.Streams;

public sealed class Api : IServices
{
    private readonly YoutubeClient youtubeClient = new();
    private static volatile bool running;

    public bool isRunning => running;

    public async Task<bool> IsVideoAvailable(string videoId)
    {
        try
        {
            await youtubeClient.Videos.GetAsync(videoId);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public async Task<VideoInfo> GetVideoInfo(string videoId)
    {
        var video = await youtubeClient.Videos.GetAsync(videoId);
        var streams = await youtubeClient.Videos.Streams.GetManifestAsync(video.Id);
        var videoStream = streams.GetMuxedStreams().GetWithHighestVideoQuality();
        var audioStream = streams.GetAudioOnlyStreams().GetWithHighestBitrate();

        return new VideoInfo(
            Title: video.Title,
            Author: video.Author.ChannelTitle,
            Duration: video.Duration,
            ThumbnailUrl: video.Thumbnails.OrderByDescending(item => item.Resolution.Area).First().Url,
            VideoUrl: videoStream.Url,
            AudioUrl: audioStream.Url);
    }

    public async Task DownloadVideo(string videoId, string format)
    {
        var normalizedFormat = format.Trim().TrimStart('.').ToLowerInvariant();
        if (normalizedFormat is not ("mp4" or "webm"))
        {
            throw new ArgumentException("Supported formats are mp4 and webm.", nameof(format));
        }

        var video = await youtubeClient.Videos.GetAsync(videoId);
        var streams = await youtubeClient.Videos.Streams.GetManifestAsync(video.Id);
        var stream = streams
            .GetMuxedStreams()
            .Where(item => item.Container.Name.Equals(normalizedFormat, StringComparison.OrdinalIgnoreCase))
            .GetWithHighestVideoQuality();

        var downloadDirectory = Path.Combine(Environment.CurrentDirectory, "downloads");
        Directory.CreateDirectory(downloadDirectory);
        var outputPath = Path.Combine(downloadDirectory, $"{video.Id}.{normalizedFormat}");

        await youtubeClient.Videos.Streams.DownloadAsync(stream, outputPath);
    }

    public static async Task Start(string[]? args = null)
    {
        var builder = WebApplication.CreateBuilder(args ?? []);
        builder.Services.AddOpenApi();
        builder.Services.AddSingleton<Api>();

        var app = builder.Build();

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
        }

        app.UseHttpsRedirection();
        app.MapGet("/videos/{videoId}/available", (string videoId, Api service) =>
            service.IsVideoAvailable(videoId));
        app.MapGet("/videos/{videoId}/info", (string videoId, Api service) =>
            service.GetVideoInfo(videoId));
        app.MapPost("/videos/{videoId}/download", (string videoId, string format, Api service) =>
            service.DownloadVideo(videoId, format));

        try
        {
            running = true;
            await app.RunAsync("https://localhost:8000");
        }
        finally
        {
            running = false;
        }
    }
}
