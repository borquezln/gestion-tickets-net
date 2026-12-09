using System.Text.Json.Serialization;

namespace GestionTickets.Api.Contracts;

public sealed record ErrorResponse(
    string Type,
    string Title,
    int Status,
    string Detail,
    string Code,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyDictionary<string, string[]>? Errors,
    string CorrelationId,
    DateTimeOffset Timestamp);
