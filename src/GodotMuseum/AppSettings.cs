namespace BCSVRMuseum;

/// <summary>
/// Represents startup settings loaded from the config file.
/// </summary>
public sealed class AppSettings
{
	public string ServerIp { get; set; } = "10.34.64.81";
	public bool Tutorial { get; init; } = false;
	public string Query { get; set; } = "default";
}
