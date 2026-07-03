namespace Circle.App.Services;

public class AppSettings
{
#if DEBUG
    public const string LinkServerBaseUrl = "http://10.0.2.2:5280";
#else
    public const string LinkServerBaseUrl = "https://circle.junctus.net";
#endif
    public string DeviceToken { get; set; } = string.Empty;
    public Guid DeviceId { get; set; }
    public Guid? PrimaryGroupId { get; set; }
    public Guid? LocalMemberId { get; set; }
    public byte[] GroupKey { get; set; } = [];
    public bool UseRussian { get; set; } = true;
}

public class AppStateService
{
    public AppSettings Settings { get; } = new();
    public bool IsInitialized { get; set; }
}
