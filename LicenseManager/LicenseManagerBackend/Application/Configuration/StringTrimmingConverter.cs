using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LicenseManagerBackend.Application.Configuration
{
    /// <summary>
    /// A global JSON converter that automatically trims leading and trailing whitespaces
    /// from all string inputs during deserialization.
    /// </summary>
    public class StringTrimmingConverter : JsonConverter<string>
    {
        public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            var value = reader.GetString();
            return value?.Trim();
        }

        public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options)
        {
            writer.WriteStringValue(value);
        }
    }
}
