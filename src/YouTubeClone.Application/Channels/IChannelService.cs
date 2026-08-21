namespace YouTubeClone.Application.Channels;

public interface IChannelService
{
    Task<ChannelDetailDto> GetBySlugAsync(string slug, CancellationToken cancellationToken = default);
}
