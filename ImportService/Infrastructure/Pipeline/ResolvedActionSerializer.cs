using System.Text.Json;
using System.Text.Json.Serialization;
using ImportService.Application.Abstractions.Pipeline;
using ImportService.Domain.Enums;

namespace ImportService.Infrastructure.Pipeline;

/// <summary>
/// Polymorphic JSON converter for <see cref="ResolvedAction"/> and its subtypes.
/// Uses a <c>"$type"</c> discriminator field to distinguish between the four action kinds.
/// </summary>
public sealed class ResolvedActionJsonConverter : JsonConverter<ResolvedAction>
{
    public override ResolvedAction Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        using var doc = JsonDocument.ParseValue(ref reader);
        var root = doc.RootElement;

        if (!root.TryGetProperty("$type", out var typeElement))
            throw new JsonException("Missing '$type' discriminator on ResolvedAction JSON.");

        var typeDiscriminator = typeElement.GetString()
            ?? throw new JsonException("'$type' discriminator is null.");

        if (!root.TryGetProperty("EntityType", out var entityTypeElement))
            throw new JsonException("Missing 'EntityType' property on ResolvedAction JSON.");

        var entityType = Enum.Parse<EntityType>(entityTypeElement.GetString()
            ?? throw new JsonException("'EntityType' value is null."));

        return typeDiscriminator switch
        {
            "skip" => new SkipAction(
                entityType,
                root.GetProperty("Reason").GetString()
                    ?? throw new JsonException("Missing 'Reason' on SkipAction.")),

            "fail" => new FailAction(
                entityType,
                root.GetProperty("Reason").GetString()
                    ?? throw new JsonException("Missing 'Reason' on FailAction.")),

            "create" => new CreateAction(
                entityType,
                root.GetProperty("Command").Clone()),

            "update" => new UpdateAction(
                entityType,
                root.GetProperty("Command").Clone()),

            _ => throw new JsonException($"Unknown '$type' discriminator value: '{typeDiscriminator}'.")
        };
    }

    public override void Write(Utf8JsonWriter writer, ResolvedAction value, JsonSerializerOptions options)
    {
        writer.WriteStartObject();

        switch (value)
        {
            case SkipAction skip:
                writer.WriteString("$type", "skip");
                writer.WriteString("EntityType", skip.EntityType.ToString());
                writer.WriteString("Reason", skip.Reason);
                break;

            case FailAction fail:
                writer.WriteString("$type", "fail");
                writer.WriteString("EntityType", fail.EntityType.ToString());
                writer.WriteString("Reason", fail.Reason);
                break;

            case CreateAction create:
                writer.WriteString("$type", "create");
                writer.WriteString("EntityType", create.EntityType.ToString());
                writer.WritePropertyName("Command");
                JsonSerializer.Serialize(writer, create.Command, create.Command.GetType(), options);
                break;

            case UpdateAction update:
                writer.WriteString("$type", "update");
                writer.WriteString("EntityType", update.EntityType.ToString());
                writer.WritePropertyName("Command");
                JsonSerializer.Serialize(writer, update.Command, update.Command.GetType(), options);
                break;

            default:
                throw new JsonException($"Unhandled ResolvedAction subtype: {value.GetType().Name}.");
        }

        writer.WriteEndObject();
    }
}

/// <summary>
/// Static entry point for serializing and deserializing <see cref="ResolvedAction"/> values
/// using polymorphic JSON via <see cref="ResolvedActionJsonConverter"/>.
/// </summary>
public static class ResolvedActionSerializer
{
    private static readonly JsonSerializerOptions _options = new()
    {
        Converters = { new ResolvedActionJsonConverter() }
    };

    public static string Serialize(ResolvedAction action) =>
        JsonSerializer.Serialize(action, _options);

    public static ResolvedAction Deserialize(string json) =>
        JsonSerializer.Deserialize<ResolvedAction>(json, _options)
            ?? throw new InvalidOperationException("ResolvedAction deserialized to null.");
}
