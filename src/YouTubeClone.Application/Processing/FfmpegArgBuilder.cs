namespace YouTubeClone.Application.Processing;

public static class FfmpegArgBuilder
{
    public const int HqMaxHeight = 1080;
    public const int LqMaxHeight = 480;
    public const int HqVideoKbps = 5000;
    public const int LqVideoKbps = 1000;
    public const int HqAudioKbps = 160;
    public const int LqAudioKbps = 96;

    public static int CappedEvenHeight(int sourceHeight, int maxHeight)
    {
        if (sourceHeight <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(sourceHeight), "Source height must be positive.");
        }

        var height = Math.Min(sourceHeight, maxHeight);
        if (height % 2 != 0)
        {
            height--;
        }

        return Math.Max(height, 2);
    }

    public static string HqObjectKey(Guid videoId) => $"videos/{videoId}/hq.mp4";

    public static string LqObjectKey(Guid videoId) => $"videos/{videoId}/lq.mp4";

    public static string ThumbObjectKey(Guid videoId) => $"videos/{videoId}/thumb.jpg";

    public static string[] TranscodeArgs(string inputPath, string outputPath, int height, int videoKbps, int audioKbps) =>
    [
        "-y",
        "-i", inputPath,
        "-vf", $"scale=-2:{height}",
        "-c:v", "libx264",
        "-preset", "veryfast",
        "-b:v", $"{videoKbps}k",
        "-c:a", "aac",
        "-b:a", $"{audioKbps}k",
        "-movflags", "+faststart",
        outputPath
    ];

    public static string[] ThumbnailArgs(string inputPath, string outputPath) =>
    [
        "-y",
        "-ss", "1",
        "-i", inputPath,
        "-frames:v", "1",
        "-q:v", "3",
        outputPath
    ];

    public static string[] ProbeArgs(string inputPath) =>
    [
        "-v", "error",
        "-print_format", "json",
        "-show_entries", "format=duration:stream=width,height",
        "-select_streams", "v:0",
        inputPath
    ];
}
