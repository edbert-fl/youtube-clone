namespace YouTubeClone.Infrastructure.Options;

public sealed class CognitoOptions
{
    public const string SectionName = "Cognito";

    public bool Enabled { get; set; }

    public string Region { get; set; } = "us-east-1";

    public string UserPoolId { get; set; } = string.Empty;

    public string ClientId { get; set; } = string.Empty;
}
