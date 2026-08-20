using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using YouTubeClone.Infrastructure.Processing;

namespace YouTubeClone.UnitTests;

public class FfmpegVideoProcessorTests
{
    [Fact]
    public async Task CorruptFile_Throws()
    {
        if (!TestTooling.FfmpegAvailable())
        {
            return;
        }

        var workDir = Path.Combine(Path.GetTempPath(), "ytc-test", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workDir);
        var corruptPath = Path.Combine(workDir, "corrupt.mp4");
        await File.WriteAllTextAsync(corruptPath, "not-a-video");

        var processor = new FfmpegVideoProcessor(NullLogger<FfmpegVideoProcessor>.Instance);

        var act = () => processor.TranscodeAsync(corruptPath, workDir, Guid.NewGuid());

        await act.Should().ThrowAsync<InvalidOperationException>();

        try
        {
            Directory.Delete(workDir, recursive: true);
        }
        catch
        {
            // Best-effort cleanup.
        }
    }
}

internal static class TestTooling
{
    public static bool FfmpegAvailable()
    {
        try
        {
            using var process = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = "ffmpeg",
                Arguments = "-version",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            });

            if (process is null)
            {
                return false;
            }

            process.WaitForExit(5000);
            return process.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }
}
