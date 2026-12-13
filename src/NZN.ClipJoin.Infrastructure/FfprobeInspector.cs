using System.Globalization;
using System.Text.Json;

namespace NZN.ClipJoin.Infrastructure;

public sealed record StreamSideData(double? Rotation);

public sealed record MediaStream(
    int Index, string? CodecType, string? CodecName, string? CodecTagString, string? Profile, int? Level,
    int? Width, int? Height, string? PixFmt, string? FieldOrder, string? SampleAspectRatio,
    string? RFrameRate, string? AvgFrameRate, string? SampleRate, int? Channels, string? ChannelLayout,
    string? TimeBase, string? ExtradataHash, string? NbFrames, Dictionary<string, string>? Tags,
    StreamSideData[]? SideDataList)
{
    public string? FrameRate => RFrameRate is null or "0/0" ? AvgFrameRate : RFrameRate;
    public double? Rotation => SideDataList?.FirstOrDefault(item => item.Rotation.HasValue)?.Rotation;

    internal object InputConfiguration => new
    {
        CodecType, CodecName, CodecTagString, Profile, Level, Width, Height, PixFmt, FieldOrder, SampleAspectRatio, Rotation,
        FrameRate = CodecType == "video" ? FrameRate : null, SampleRate, Channels, ChannelLayout, TimeBase,
        ExtradataHash = CodecType is "video" or "audio" ? ExtradataHash : null
    };

    internal bool MatchesOutput(MediaStream output) =>
        CodecType == output.CodecType && CodecName == output.CodecName &&
        (CodecType != "data" || CodecTagString == output.CodecTagString) &&
        Width == output.Width && Height == output.Height && Rotation == output.Rotation &&
        (CodecType != "video" || FrameRate == output.FrameRate) &&
        SampleRate == output.SampleRate && Channels == output.Channels && PixFmt == output.PixFmt;
}

public sealed record MediaInfo(IReadOnlyList<MediaStream> Streams, double DurationSeconds,
    long SizeBytes, IReadOnlyDictionary<string, string> Tags);

public sealed class FfprobeInspector(FfmpegTools tools)
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };
    private const string StreamFields = "index,codec_type,codec_name,codec_tag_string,profile,level,width,height,pix_fmt,field_order,sample_aspect_ratio,r_frame_rate,avg_frame_rate,sample_rate,channels,channel_layout,time_base,extradata_hash,nb_frames";

    public async Task<MediaInfo> InspectAsync(string path, CancellationToken cancellationToken)
    {
        string output = await MediaProcess.RunAsync(tools.FfprobePath,
            ["-v", "error", "-protocol_whitelist", "file", "-f", "mov", "-show_entries",
                $"format=duration,size:format_tags:stream={StreamFields}:stream_tags:stream_side_data=rotation",
                "-show_data_hash", "sha256", "-of", "json", Path.GetFullPath(path)],
            cancellationToken, strictErrors: true).ConfigureAwait(false);

        try
        {
            var probe = JsonSerializer.Deserialize<ProbeResponse>(output, JsonOptions);
            if (probe?.Format is not { } format || probe.Streams is not { Length: > 0 } streams ||
                !double.TryParse(format.Duration, CultureInfo.InvariantCulture, out double seconds) ||
                !double.IsFinite(seconds) || seconds <= 0 ||
                !long.TryParse(format.Size, CultureInfo.InvariantCulture, out long bytes) || bytes <= 0 ||
                !streams.Any(stream => stream.CodecType == "video"))
            {
                throw new IOException($"FFprobe could not verify an MP4 video with a positive size and duration: {Path.GetFileName(path)}");
            }

            return new MediaInfo(streams, seconds, bytes, format.Tags ?? []);
        }
        catch (JsonException e)
        {
            throw new IOException($"FFprobe returned unreadable stream data for {Path.GetFileName(path)}.", e);
        }
    }

    private sealed record ProbeResponse(MediaStream[]? Streams, ProbeFormat? Format);
    private sealed record ProbeFormat(string? Duration, string? Size, Dictionary<string, string>? Tags);
}
