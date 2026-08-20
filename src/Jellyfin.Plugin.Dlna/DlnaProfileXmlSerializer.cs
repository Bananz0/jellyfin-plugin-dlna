using System;
using System.IO;
using System.Text;
using System.Xml;
using System.Xml.Serialization;
using Jellyfin.Plugin.Dlna.Model;
using MediaBrowser.Model.Dlna;

namespace Jellyfin.Plugin.Dlna;

/// <summary>
/// Serializes DLNA device profiles while working around Jellyfin 12's obsolete nullable
/// <see cref="TranscodingProfile.BreakOnNonKeyFrames"/> XML attribute.
/// </summary>
internal static class DlnaProfileXmlSerializer
{
    private static readonly object SerializerLock = new();
    private static readonly XmlSerializer Serializer = CreateSerializer();

    public static DlnaDeviceProfile DeserializeFromFile(string path)
    {
        using var stream = File.OpenRead(path);
        using var reader = XmlReader.Create(stream, new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null
        });
        lock (SerializerLock)
        {
            return (DlnaDeviceProfile)(Serializer.Deserialize(reader)
                ?? throw new InvalidOperationException($"DLNA profile '{path}' was empty."));
        }
    }

    public static void SerializeToFile(DeviceProfile profile, string path)
    {
        ArgumentNullException.ThrowIfNull(profile);

        if (profile is not DlnaDeviceProfile dlnaProfile)
        {
            throw new ArgumentException("Only DLNA device profiles can be serialized.", nameof(profile));
        }

        var settings = new XmlWriterSettings
        {
            Encoding = new UTF8Encoding(false),
            Indent = true
        };

        using var writer = XmlWriter.Create(path, settings);
        lock (SerializerLock)
        {
            Serializer.Serialize(writer, dlnaProfile);
        }
    }

    private static XmlSerializer CreateSerializer()
    {
        var overrides = new XmlAttributeOverrides();
        overrides.Add(
            typeof(TranscodingProfile),
            "BreakOnNonKeyFrames",
            new XmlAttributes { XmlIgnore = true });

        return new XmlSerializer(typeof(DlnaDeviceProfile), overrides);
    }
}
