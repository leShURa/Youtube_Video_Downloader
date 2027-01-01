public interface IServices
{
    bool isRunning { get; }
    Task<bool> IsVideoAvailable(string videoId);
    Task<VideoInfo> GetVideoInfo(string videoId);
    Task DownloadVideo(string videoId, string format);
}
