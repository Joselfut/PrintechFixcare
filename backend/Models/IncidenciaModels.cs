namespace PrintechFixcare.Api.Models;

public sealed record IncidenciaDto(
    string Id,
    string Model,
    string Code,
    string Category,
    string Priority,
    string Cause,
    List<string> Steps,
    string UpdatedAt,
    string? Notes = null
);

public sealed record IncidenciaRequest(
    string? Id,
    string Model,
    string Code,
    string Category,
    string Priority,
    string Cause,
    List<string>? Steps,
    string? Notes = null
);

public sealed record ConsultaRequest(
    string? IncidenciaId,
    string? TerminoBusqueda
);
