using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LicenseManagerBackend.Application.Configuration
{
    public class UtcDateTimeConverter : JsonConverter<DateTime>
    {
        public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TryGetDateTime(out DateTime date))
            {
                return date.Kind == DateTimeKind.Unspecified 
                    ? DateTime.SpecifyKind(date, DateTimeKind.Utc) 
                    : date.ToUniversalTime();
            }
            return DateTime.MinValue;
        }

        public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
        {
            writer.WriteStringValue(
                value.Kind == DateTimeKind.Unspecified 
                    ? DateTime.SpecifyKind(value, DateTimeKind.Utc) 
                    : value.ToUniversalTime()
            );
        }
    }

    public class NullableUtcDateTimeConverter : JsonConverter<DateTime?>
    {
        public override DateTime? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null)
                return null;
                
            if (reader.TryGetDateTime(out DateTime date))
            {
                return date.Kind == DateTimeKind.Unspecified 
                    ? DateTime.SpecifyKind(date, DateTimeKind.Utc) 
                    : date.ToUniversalTime();
            }
            return null;
        }

        public override void Write(Utf8JsonWriter writer, DateTime? value, JsonSerializerOptions options)
        {
            if (value.HasValue)
            {
                writer.WriteStringValue(
                    value.Value.Kind == DateTimeKind.Unspecified 
                        ? DateTime.SpecifyKind(value.Value, DateTimeKind.Utc) 
                        : value.Value.ToUniversalTime()
                );
            }
            else
            {
                writer.WriteNullValue();
            }
        }
    }
}
