using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Sonntag.Core;

/// <summary>Uhrzeiten sind im Kern Minuten seit Mitternacht, in Daten und Texten „08:14“.</summary>
public static class Clock
{
    public static string Format(int minute) => $"{minute / 60:00}:{minute % 60:00}";

    public static bool TryParse(string text, out int minute)
    {
        minute = 0;
        var parts = text.Split(':');
        if (parts.Length != 2
            || !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var h)
            || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var m)
            || h > 23 || m > 59)
        {
            return false;
        }

        minute = h * 60 + m;
        return true;
    }

    public static int Parse(string text) =>
        TryParse(text, out var minute) ? minute : throw new FormatException($"Keine Uhrzeit: „{text}“");
}

/// <summary>Liest „08:14“ aus JSON als Minuten.</summary>
public sealed class ClockConverter : JsonConverter<int>
{
    public override int Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        Clock.Parse(reader.GetString() ?? "");

    public override void Write(Utf8JsonWriter writer, int value, JsonSerializerOptions options) =>
        writer.WriteStringValue(Clock.Format(value));
}
