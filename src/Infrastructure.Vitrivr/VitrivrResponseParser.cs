using System.Text.Json;
using Core;
using Logger;
using Models;

namespace Infrastructure.Vitrivr;

/// <summary>
/// Converts a Vitrivr response into search results used by the application.
/// </summary>
public static class VitrivrResponseParser
{
	private static readonly EventLogger Log = new(nameof(VitrivrResponseParser));
	private static readonly JsonSerializerOptions SerializerOptions = new() { IncludeFields = true };

	/// <summary>
	/// Reads a Vitrivr response and creates a media search result.
	/// </summary>
	/// <param name="responseText">The response text returned by Vitrivr.</param>
	/// <param name="mediaFolderPath">The local media folder used by the application.</param>
	/// <param name="mediaBaseUrl">The base web address for downloading media.</param>
	/// <returns>The parsed search result.</returns>
	public static SearchResult Parse(string responseText, string mediaFolderPath, string mediaBaseUrl)
	{
		try
		{
			var response = JsonSerializer.Deserialize<Root>(responseText, SerializerOptions) ?? throw new JsonException("Vitrivr returned an empty JSON response.");
			var items = new List<SearchResultItem>();
			var seenLocalPaths = new List<string>();

			foreach (var retrievable in response.Retrievables)
			{
				var item = MapRetrievable(retrievable, mediaFolderPath, mediaBaseUrl);
				if (item == null)
					continue;

				if (seenLocalPaths.Contains(item.LocalPath))
				{
					Log.Info($"Skipping duplicate media file '{item.Name}'.");
					continue;
				}

				seenLocalPaths.Add(item.LocalPath);
				items.Add(item);
			}

			Log.Info($"Parsed Vitrivr response. Items={items.Count}");
			return SearchResult.FromItems(items);
		}
		catch (Exception exception)
		{
			Log.Error("Failed to parse Vitrivr response", exception);
			return SearchResult.Failure(exception.Message);
		}
	}

	/// <summary>
	/// Converts a Vitrivr search item into an application search item.
	/// </summary>
	/// <param name="retrievable">The Vitrivr item to change.</param>
	/// <param name="mediaFolderPath">The local media folder used by the application.</param>
	/// <param name="mediaBaseUrl">The base web address for downloading media.</param>
	/// <returns>The search item, or <see langword="null"/> if its media type is not supported.</returns>
	private static SearchResultItem? MapRetrievable(Retrievable retrievable, string mediaFolderPath, string mediaBaseUrl)
	{
		var parent = retrievable.Relationship?.PartOf;
		var sourcePath = retrievable.Descriptors?.FilePath ?? parent?.Descriptors?.FilePath;

		if (string.IsNullOrWhiteSpace(sourcePath))
			return null;

		var exhibitionFolder = GetExhibitionFolder(sourcePath);

		if (string.IsNullOrWhiteSpace(exhibitionFolder))
		{
			Log.Info($"No exhibition folder found in '{sourcePath}'.");
			return null;
		}
		var vector = retrievable.Descriptors?.ClipVector.Where(value => value.HasValue).Select(value => value!.Value).ToArray() ?? [];

		var fileName = ExtractFileName(sourcePath!);
		var mediaType = DetectMediaType(fileName);

		if (mediaType == MediaType.Unknown)
		{
			Log.Info($"Skipping unsupported media file '{fileName}'. Supported source formats are .jpg, .ogv, .glb and .pck.");
			return null;
		}

		fileName = GetRuntimeFileName(fileName, mediaType);
		var mediaFolderName = GetMediaFolderName(mediaType);
		var localPath = Path.Combine(
			mediaFolderPath,
			exhibitionFolder,
			mediaFolderName,
			fileName
		);

		var remoteUrl = mediaBaseUrl.TrimEnd('/')
		                + "/" + Uri.EscapeDataString(exhibitionFolder)
		                + "/" + mediaFolderName
		                + "/" + Uri.EscapeDataString(fileName);
		var startTimeSeconds = ToSeconds(retrievable.Descriptors?.TimeStart);
		var metadata = new MediaMetadata(parent?.Id ?? retrievable.Id);

		return new SearchResultItem(vector, mediaType, localPath, remoteUrl, startTimeSeconds, metadata);
	}

	/// <summary>
	/// Changes nanoseconds to whole seconds when the value is valid.
	/// </summary>
	/// <param name="nanoseconds">The timestamp in nanoseconds.</param>
	/// <returns>The time in seconds or <see langword="null"/> if it is missing or outside the valid range.</returns>
	private static int? ToSeconds(long? nanoseconds)
	{
		var seconds = nanoseconds / 1_000_000_000;
		return seconds is >= 0 and <= int.MaxValue ? (int)seconds.Value : null;
	}

	/// <summary>
	/// Extracts the file name from a Windows path, Unix path, or file URI.
	/// Decodes URL-encoded characters when necessary.
	/// </summary>
	/// <param name="path">The original media file path or file URI.</param>
	/// <returns>The decoded file name.</returns>
	private static string ExtractFileName(string path)
	{
		if (Uri.TryCreate(path, UriKind.Absolute, out var uri) && uri.IsFile)
		{
			path = uri.LocalPath;
		}

		return Path.GetFileName(path.Replace('\\', '/'));
	}

	/// <summary>
	/// Gets the media type from the file ending.
	/// </summary>
	/// <param name="fileName">The media file name.</param>
	/// <returns>The detected media type.</returns>
	private static MediaType DetectMediaType(string fileName)
	{
		return Path.GetExtension(fileName).ToLowerInvariant() switch
		{
			".jpg" or ".jpeg" or ".png" or ".webp"
				or ".tif" or ".tiff" or ".bmp"
				=> MediaType.Image,

			".mp4" or ".webm" or ".mov" or ".avi"
				or ".mkv" or ".m4v" or ".ogv" or ".ogg"
				=> MediaType.Video,

			".glb" or ".pck"
				=> MediaType.Object3D,

			_ => MediaType.Unknown
		};
	}

	/// <summary>
	/// Changes 3D model file names to use the Godot package ending and keeps other file names unchanged.
	/// </summary>
	/// <param name="sourceFileName">The original media file name.</param>
	/// <param name="mediaType">The detected media type.</param>
	/// <returns>The file name to use for the media.</returns>
	private static string GetRuntimeFileName(
		string sourceFileName,
		MediaType mediaType)
	{
		return mediaType switch
		{
			MediaType.Image => Path.ChangeExtension(sourceFileName, ".jpg"),
			MediaType.Video => Path.ChangeExtension(sourceFileName, ".ogv"),
			MediaType.Object3D => Path.ChangeExtension(sourceFileName, ".pck"),
			_ => sourceFileName
		};
	}

	/// <summary>
	/// Gets the folder for a supported media type.
	/// </summary>
	/// <param name="mediaType">The media type to locate.</param>
	/// <returns>The folder name for the media type.</returns>
	private static string GetMediaFolderName(MediaType mediaType)
	{
		return mediaType switch
		{
			MediaType.Image => "images",
			MediaType.Video => "videos",
			MediaType.Object3D => "3dPck",
			_ => throw new InvalidOperationException($"Unsupported media type: {mediaType}")
		};
	}
	/// <summary>
	/// Extracts the exhibition folder from the original media path.
	/// </summary>
	/// <param name="sourcePath">The media file path returned by Vitrivr.</param>
	/// <returns>The exhibition folder name, or <see langword="null"/>
	/// if no exhibition folder is found.</returns>
	private static string? GetExhibitionFolder(string sourcePath)
	{
		var parts = sourcePath.Replace('\\', '/').Split('/');

		var index = Array.IndexOf(parts, "virtulearn-media");

		return index >= 0 && index + 1 < parts.Length
			? parts[index + 1]
			: null;
	}
}
