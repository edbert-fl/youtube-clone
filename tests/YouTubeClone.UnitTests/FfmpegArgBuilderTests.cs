using FluentAssertions;
using YouTubeClone.Application.Processing;

namespace YouTubeClone.UnitTests;

public class FfmpegArgBuilderTests
{
    [Theory]
    [InlineData(720, 1080, 720)]
    [InlineData(1080, 1080, 1080)]
    [InlineData(2160, 1080, 1080)]
    [InlineData(480, 480, 480)]
    [InlineData(720, 480, 480)]
    public void CappedEvenHeight_NeverUpscales(int source, int max, int expected)
    {
        FfmpegArgBuilder.CappedEvenHeight(source, max).Should().Be(expected);
    }

    [Fact]
    public void CappedEvenHeight_MakesOddHeightEven()
    {
        FfmpegArgBuilder.CappedEvenHeight(721, 1080).Should().Be(720);
    }

    [Fact]
    public void ObjectKeys_UseVideoPrefix()
    {
        var id = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");

        FfmpegArgBuilder.HqObjectKey(id).Should().Be($"videos/{id}/hq.mp4");
        FfmpegArgBuilder.LqObjectKey(id).Should().Be($"videos/{id}/lq.mp4");
        FfmpegArgBuilder.ThumbObjectKey(id).Should().Be($"videos/{id}/thumb.jpg");
    }

    [Fact]
    public void TranscodeArgs_IncludeScaleAndFaststart()
    {
        var args = FfmpegArgBuilder.TranscodeArgs("in.mp4", "out.mp4", 480, 1000, 96);

        args.Should().Contain("-vf");
        args.Should().Contain("scale=-2:480");
        args.Should().Contain("+faststart");
        args.Should().NotContain("scale=-2:1080");
    }
}
