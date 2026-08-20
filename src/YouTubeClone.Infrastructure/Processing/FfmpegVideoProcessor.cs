using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using YouTubeClone.Application.Processing;

namespace YouTubeClone.Infrastructure.Processing;

public sealed class FfmpegVideoProcessor(ILogger<FfmpegVideoProcessor> logger) : IVideoProcessor
{
    public async Task<TranscodeOutputs> TranscodeAsync(
        string inputPath,
        string outputDirectory,
        Guid videoId,
        CancellationToken cancellationToken = default)
    {
        var probe = await ProbeAsync(inputPath, cancellationToken);
        var hqHeight = FfmpegArgBuilder.CappedEvenHeight(probe.Height, FfmpegArgBuilder.HqMaxHeight);
        var lqHeight = FfmpegArgBuilder.CappedEvenHeight(probe.Height, FfmpegArgBuilder.LqMaxHeight);

        var hqPath = Path.Combine(outputDirectory, "hq.mp4");
        var lqPath = Path.Combine(outputDirectory, "lq.mp4");
        var thumbPath = Path.Combine(outputDirectory, "thumb.jpg");

        await RunAsync("ffmpeg", FfmpegArgBuilder.TranscodeArgs(
            inputPath, hqPath, hqHeight, FfmpegArgBuilder.HqVideoKbps, FfmpegArgBuilder.HqAudioKbps), cancellationToken);
        await RunAsync("ffmpeg", FfmpegArgBuilder.TranscodeArgs(
            inputPath, lqPath, lqHeight, FfmpegArgBuilder.LqVideoKbps, FfmpegArgBuilder.LqAudioKbps), cancellationToken);
        await RunAsync("ffmpeg", FfmpegArgBuilder.ThumbnailArgs(inputPath, thumbPath), cancellationToken);

        var hqInfo = new FileInfo(hqPath);
        var lqInfo = new FileInfo(lqPath);
        if (!hqInfo.Exists || !lqInfo.Exists || !File.Exists(thumbPath))
        {
            throw new InvalidOperationException("FFmpeg did not produce expected outputs.");
        }

        var hqWidth = ScaleWidth(probe.Width, probe.Height, hqHeight);
        var lqWidth = ScaleWidth(probe.Width, probe.Height, lqHeight);

        logger.LogInformation(
            "Transcoded video {VideoId} {SourceWidth}x{SourceHeight} -> HQ {HqHeight}p LQ {LqHeight}p",
            videoId, probe.Width, probe.Height, hqHeight, lqHeight);

        return new TranscodeOutputs(
            probe.DurationSeconds,
            probe.Width,
            probe.Height,
            new RenditionOutput(hqPath, FfmpegArgBuilder.HqObjectKey(videoId), hqWidth, hqHeight, FfmpegArgBuilder.HqVideoKbps, hqInfo.Length),
            new RenditionOutput(lqPath, FfmpegArgBuilder.LqObjectKey(videoId), lqWidth, lqHeight, FfmpegArgBuilder.LqVideoKbps, lqInfo.Length),
            new ThumbnailOutput(thumbPath, FfmpegArgBuilder.ThumbObjectKey(videoId), probe.Width, probe.Height));
    }

    private static int ScaleWidth(int sourceWidth, int sourceHeight, int targetHeight)
    {
        var width = (int)Math.Round(sourceWidth * (targetHeight / (double)sourceHeight));
        if (width % 2 != 0)
        {
            width--;
        }

        return Math.Max(width, 2);
    }

    private async Task<ProbeResult> ProbeAsync(string inputPath, CancellationToken cancellationToken)
    {
        var json = await RunAsync("ffprobe", FfmpegArgBuilder.ProbeArgs(inputPath), cancellationToken, captureStdout: true);
        using var doc = JsonDocument.Parse(json);

        var stream = doc.RootElement.GetProperty("streams")[0];
        var width = stream.GetProperty("width").GetInt32();
        var height = stream.GetProperty("height").GetInt32();
        var durationText = doc.RootElement.GetProperty("format").GetProperty("duration").GetString() ?? "0";
        var duration = (int)Math.Round(double.Parse(durationText, CultureInfo.InvariantCulture));

        return new ProbeResult(width, height, Math.Max(duration, 1));
    }

    private async Task<string> RunAsync(
        string fileName,
        string[] args,
        CancellationToken cancellationToken,
        bool captureStdout = false)
    {
        var start = new ProcessStartInfo
        {
            FileName = fileName,
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        foreach (var arg in args)
        {
            start.ArgumentList.Add(arg);
        }

        using var process = new Process { StartInfo = start };
        var stderr = new StringBuilder();
        var stdout = new StringBuilder();
        process.ErrorDataReceived += (_, e) =>
        {
            if (e.Data is not null)
            {
                stderr.AppendLine(e.Data);
            }
        };
        process.OutputDataReceived += (_, e) =>
        {
            if (e.Data is not null)
            {
                stdout.AppendLine(e.Data);
            }
        };

        if (!process.Start())
        {
            throw new InvalidOperationException($"Failed to start {fileName}.");
        }

        await using var _ = cancellationToken.Register(() =>
        {
            try
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                }
            }
            catch
            {
                // Best-effort cancel.
            }
        });

        process.BeginErrorReadLine();
        process.BeginOutputReadLine();
        await process.WaitForExitAsync(cancellationToken);

        if (process.ExitCode != 0)
        {
            logger.LogError("{Tool} failed ({ExitCode}): {Error}", fileName, process.ExitCode, stderr);
            throw new InvalidOperationException($"{fileName} failed with exit code {process.ExitCode}.");
        }

        return captureStdout ? stdout.ToString() : string.Empty;
    }

    private sealed record ProbeResult(int Width, int Height, int DurationSeconds);
}
