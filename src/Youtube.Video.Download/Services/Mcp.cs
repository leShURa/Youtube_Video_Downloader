using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;
using System.ComponentModel;
using YoutubeExplode;
using YoutubeExplode.Videos.Streams;

[McpServerToolType]
public sealed class Mcp : IServices
{
    private readonly YoutubeClient youtubeClient = new();
    private static volatile bool running;

    public bool isRunning => running;

    [McpServerTool, Description("Find whether a YouTube video is available.")]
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

    [McpServerTool, Description("Get information about a YouTube video.")]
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

    [McpServerTool, Description("Download a YouTube video as an MP4 or WebM file.")]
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
        try
        {
            var builder = Host.CreateApplicationBuilder(args ?? []);
            builder.Logging.AddConsole(options =>
                options.LogToStandardErrorThreshold = LogLevel.Trace);
            builder.Services.AddSingleton<Mcp>();
            builder.Services
                .AddMcpServer()
                .WithStdioServerTransport()
                .WithToolsFromAssembly();

            running = true;
            await builder.Build().RunAsync();
        }
        finally
        {
            running = false;
        }
    }
}
