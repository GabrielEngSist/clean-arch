using System.Text.Json;

using Dev.Time.Tracker.Application.Ingestion;

namespace Dev.Time.Tracker.Application.Ingestion;

public sealed class InboundEventParser : IInboundEventParser
{
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public bool TryParseEvent(string json, out InboundEventV1? parsed, out string? error)
    {
        parsed = null;
        error = null;
        if (string.IsNullOrWhiteSpace(json))
        {
            error = "O corpo do evento está vazio.";
            return false;
        }

        try
        {
            parsed = JsonSerializer.Deserialize<InboundEventV1>(json, Json);
        }
        catch (JsonException ex)
        {
            error = $"JSON inválido: {ex.Message}";
            return false;
        }

        if (parsed is null)
        {
            error = "Não foi possível ler o evento.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(parsed.Source) ||
            string.IsNullOrWhiteSpace(parsed.ExternalId) ||
            string.IsNullOrWhiteSpace(parsed.HeroExternalId) ||
            string.IsNullOrWhiteSpace(parsed.QuestType) ||
            string.IsNullOrWhiteSpace(parsed.Status))
        {
            error = "source, externalId, heroExternalId, questType e status são obrigatórios.";
            parsed = null;
            return false;
        }

        if (!string.IsNullOrWhiteSpace(parsed.Schema) &&
            !parsed.Schema.Equals("devtracker.event.v1", StringComparison.OrdinalIgnoreCase))
        {
            error = "schema deve ser devtracker.event.v1.";
            parsed = null;
            return false;
        }

        return true;
    }
}