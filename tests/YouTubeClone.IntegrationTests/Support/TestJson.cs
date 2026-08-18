using System.Text.Json;
using System.Text.Json.Serialization;

namespace YouTubeClone.IntegrationTests.Support;

internal static class TestJson
{
    public static JsonSerializerOptions Options { get; } = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };
}
