using Microsoft.Data.SqlClient;
using PrintechFixcare.Api.Models;

var builder = WebApplication.CreateBuilder(args);

var allowedLocalPorts = new HashSet<int> { 5500, 3000, 5173, 5000 };
var allowedLocalHosts = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "localhost", "127.0.0.1" };

builder.Services.AddCors(options =>
{
    options.AddPolicy("LocalDev", policy =>
    {
        policy.SetIsOriginAllowed(origin =>
                Uri.TryCreate(origin, UriKind.Absolute, out var uri)
                && uri.Scheme == Uri.UriSchemeHttp
                && allowedLocalHosts.Contains(uri.Host)
                && allowedLocalPorts.Contains(uri.Port))
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var app = builder.Build();
app.UseCors("LocalDev");

// Global: never leak exception details to clients; log the real detail.
app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        var feature = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerPathFeature>();
        app.Logger.LogError(feature?.Error, "Unhandled error on {Method} {Path}", context.Request.Method, context.Request.Path);
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsync("""{"error":"Ha ocurrido un error interno. Inténtelo de nuevo más tarde."}""");
    });
});

var connectionString = builder.Configuration.GetConnectionString("PrintechFixcare");

string RequireConnectionString()
{
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        throw new InvalidOperationException("Missing ConnectionStrings:PrintechFixcare configuration.");
    }
    return connectionString;
}

static List<string> ValidateRequiredIncidenciaFields(IncidenciaRequest? request)
{
    var errors = new List<string>();
    if (request is null)
    {
        errors.Add("El cuerpo de la solicitud es requerido.");
        return errors;
    }
    if (string.IsNullOrWhiteSpace(request.Code)) errors.Add("CodigoError es requerido.");
    if (string.IsNullOrWhiteSpace(request.Model)) errors.Add("Modelo es requerido.");
    if (string.IsNullOrWhiteSpace(request.Category)) errors.Add("Categoria es requerido.");
    if (string.IsNullOrWhiteSpace(request.Priority)) errors.Add("Prioridad es requerido.");
    if (string.IsNullOrWhiteSpace(request.Cause)) errors.Add("Causa es requerido.");
    return errors;
}

static async Task<List<string>> LoadStepsAsync(SqlConnection conn, SqlTransaction? tx, string incidenciaId)
{
    var steps = new List<string>();
    const string sql = """
        SELECT Descripcion
        FROM dbo.PasosSolucion
        WHERE IncidenciaId = @IncidenciaId
        ORDER BY Orden ASC;
        """;

    await using var cmd = new SqlCommand(sql, conn, tx);
    cmd.Parameters.AddWithValue("@IncidenciaId", incidenciaId);

    await using var reader = await cmd.ExecuteReaderAsync();
    while (await reader.ReadAsync())
    {
        steps.Add(reader.GetString(0));
    }

    return steps;
}

static async Task ReplaceStepsAsync(SqlConnection conn, SqlTransaction tx, string incidenciaId, IEnumerable<string>? steps)
{
    const string deleteSql = "DELETE FROM dbo.PasosSolucion WHERE IncidenciaId = @IncidenciaId;";
    await using (var delCmd = new SqlCommand(deleteSql, conn, tx))
    {
        delCmd.Parameters.AddWithValue("@IncidenciaId", incidenciaId);
        await delCmd.ExecuteNonQueryAsync();
    }

    if (steps is null)
    {
        return;
    }

    const string insertSql = """
        INSERT INTO dbo.PasosSolucion (IncidenciaId, Orden, Descripcion)
        VALUES (@IncidenciaId, @Orden, @Descripcion);
        """;

    var order = 1;
    foreach (var rawStep in steps)
    {
        var step = rawStep?.Trim();
        if (string.IsNullOrEmpty(step))
        {
            continue;
        }

        await using var insCmd = new SqlCommand(insertSql, conn, tx);
        insCmd.Parameters.AddWithValue("@IncidenciaId", incidenciaId);
        insCmd.Parameters.AddWithValue("@Orden", order++);
        insCmd.Parameters.AddWithValue("@Descripcion", step);
        await insCmd.ExecuteNonQueryAsync();
    }
}

app.MapGet("/api/health", async () =>
{
    try
    {
        await using var conn = new SqlConnection(RequireConnectionString());
        await conn.OpenAsync();
        await using var cmd = new SqlCommand("SELECT 1;", conn);
        await cmd.ExecuteScalarAsync();
        return Results.Ok(new { status = "healthy", database = "DB_PrintechFixcare" });
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "Health check failed for {Path}", "/api/health");
        return Results.Json(new { status = "unhealthy", error = "El servicio no está disponible en este momento." }, statusCode: StatusCodes.Status503ServiceUnavailable);
    }
});

app.MapGet("/api/incidencias", async (string? q, string? categoria) =>
{
    await using var conn = new SqlConnection(RequireConnectionString());
    await conn.OpenAsync();

    const string sql = """
        SELECT Id, Modelo, CodigoError, Categoria, Prioridad, Causa, Notas, ActualizadoEn
        FROM dbo.Incidencias
        WHERE (@Categoria IS NULL OR Categoria = @Categoria)
          AND (
              @Query IS NULL
              OR Id LIKE @LikeQuery
              OR Modelo LIKE @LikeQuery
              OR CodigoError LIKE @LikeQuery
              OR Categoria LIKE @LikeQuery
              OR Causa LIKE @LikeQuery
          )
        ORDER BY ActualizadoEn DESC, Id ASC;
        """;

    var trimmedQuery = string.IsNullOrWhiteSpace(q) ? null : q.Trim();
    var trimmedCategory = string.IsNullOrWhiteSpace(categoria) ? null : categoria.Trim();

    var rows = new List<(string Id, string Model, string Code, string Category, string Priority, string Cause, string? Notes, DateTime UpdatedAt)>();
    await using (var cmd = new SqlCommand(sql, conn))
    {
        cmd.Parameters.AddWithValue("@Categoria", (object?)trimmedCategory ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Query", (object?)trimmedQuery ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@LikeQuery", trimmedQuery is null ? DBNull.Value : $"%{trimmedQuery}%");

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            rows.Add((
                reader.GetString(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetString(4),
                reader.GetString(5),
                reader.IsDBNull(6) ? null : reader.GetString(6),
                reader.GetDateTime(7)
            ));
        }
    }

    var results = new List<IncidenciaDto>(rows.Count);
    foreach (var row in rows)
    {
        var steps = await LoadStepsAsync(conn, null, row.Id);
        results.Add(new IncidenciaDto(
            row.Id,
            row.Model,
            row.Code,
            row.Category,
            row.Priority,
            row.Cause,
            steps,
            row.UpdatedAt.ToUniversalTime().ToString("O"),
            row.Notes
        ));
    }

    return Results.Ok(results);
});

app.MapGet("/api/incidencias/{id}", async (string id) =>
{
    await using var conn = new SqlConnection(RequireConnectionString());
    await conn.OpenAsync();

    const string sql = """
        SELECT Id, Modelo, CodigoError, Categoria, Prioridad, Causa, Notas, ActualizadoEn
        FROM dbo.Incidencias
        WHERE Id = @Id;
        """;

    (string Id, string Model, string Code, string Category, string Priority, string Cause, string? Notes, DateTime UpdatedAt)? row = null;
    await using (var cmd = new SqlCommand(sql, conn))
    {
        cmd.Parameters.AddWithValue("@Id", id);
        await using var reader = await cmd.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            row = (
                reader.GetString(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetString(4),
                reader.GetString(5),
                reader.IsDBNull(6) ? null : reader.GetString(6),
                reader.GetDateTime(7)
            );
        }
    }

    if (row is null)
    {
        return Results.NotFound(new { message = $"Incidencia '{id}' not found." });
    }

    var steps = await LoadStepsAsync(conn, null, row.Value.Id);
    var dto = new IncidenciaDto(
        row.Value.Id,
        row.Value.Model,
        row.Value.Code,
        row.Value.Category,
        row.Value.Priority,
        row.Value.Cause,
        steps,
        row.Value.UpdatedAt.ToUniversalTime().ToString("O"),
        row.Value.Notes
    );

    return Results.Ok(dto);
});

app.MapPost("/api/incidencias", async (IncidenciaRequest request) =>
{
    var validationErrors = ValidateRequiredIncidenciaFields(request);
    if (validationErrors.Count > 0)
    {
        return Results.BadRequest(new { message = "Datos de incidencia inválidos.", errors = validationErrors });
    }

    var id = string.IsNullOrWhiteSpace(request.Id)
        ? $"INC-{Guid.NewGuid():N}"[..16].ToUpperInvariant()
        : request.Id.Trim();

    var now = DateTime.UtcNow;

    await using var conn = new SqlConnection(RequireConnectionString());
    await conn.OpenAsync();
    await using var tx = (SqlTransaction)await conn.BeginTransactionAsync();

    try
    {
        const string insertSql = """
            INSERT INTO dbo.Incidencias (Id, CodigoError, Modelo, Categoria, Prioridad, Causa, Notas, CreadoEn, ActualizadoEn)
            VALUES (@Id, @CodigoError, @Modelo, @Categoria, @Prioridad, @Causa, @Notas, @Now, @Now);
            """;

        await using (var cmd = new SqlCommand(insertSql, conn, tx))
        {
            cmd.Parameters.AddWithValue("@Id", id);
            cmd.Parameters.AddWithValue("@CodigoError", request.Code.Trim());
            cmd.Parameters.AddWithValue("@Modelo", request.Model.Trim());
            cmd.Parameters.AddWithValue("@Categoria", request.Category.Trim());
            cmd.Parameters.AddWithValue("@Prioridad", request.Priority.Trim());
            cmd.Parameters.AddWithValue("@Causa", request.Cause.Trim());
            cmd.Parameters.AddWithValue("@Notas", string.IsNullOrWhiteSpace(request.Notes) ? DBNull.Value : request.Notes.Trim());
            cmd.Parameters.AddWithValue("@Now", now);
            await cmd.ExecuteNonQueryAsync();
        }

        await ReplaceStepsAsync(conn, tx, id, request.Steps);
        await tx.CommitAsync();

        var savedSteps = request.Steps?
            .Select(s => s.Trim())
            .Where(s => !string.IsNullOrEmpty(s))
            .ToList() ?? new List<string>();
        var savedNotes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();

        var dto = new IncidenciaDto(
            id,
            request.Model.Trim(),
            request.Code.Trim(),
            request.Category.Trim(),
            request.Priority.Trim(),
            request.Cause.Trim(),
            savedSteps,
            now.ToString("O"),
            savedNotes
        );

        return Results.Created($"/api/incidencias/{id}", dto);
    }
    catch (Exception ex)
    {
        await tx.RollbackAsync();
        if (ex is SqlException sqlEx && (sqlEx.Number == 2601 || sqlEx.Number == 2627))
        {
            app.Logger.LogWarning(sqlEx, "Duplicate primary key creating incidencia {Id}", id);
            return Results.Conflict(new { message = $"Ya existe una incidencia con el Id '{id}'." });
        }
        app.Logger.LogError(ex, "Error creating incidencia {Id}", id);
        return Results.Json(new { error = "No se pudo crear la incidencia. Inténtelo de nuevo más tarde." }, statusCode: StatusCodes.Status500InternalServerError);
    }
});

app.MapPut("/api/incidencias/{id}", async (string id, IncidenciaRequest request) =>
{
    var validationErrors = ValidateRequiredIncidenciaFields(request);
    if (validationErrors.Count > 0)
    {
        return Results.BadRequest(new { message = "Datos de incidencia inválidos.", errors = validationErrors });
    }

    var now = DateTime.UtcNow;

    await using var conn = new SqlConnection(RequireConnectionString());
    await conn.OpenAsync();
    await using var tx = (SqlTransaction)await conn.BeginTransactionAsync();

    try
    {
        const string updateSql = """
            UPDATE dbo.Incidencias
            SET CodigoError = @CodigoError,
                Modelo = @Modelo,
                Categoria = @Categoria,
                Prioridad = @Prioridad,
                Causa = @Causa,
                Notas = @Notas,
                ActualizadoEn = @Now
            WHERE Id = @Id;
            """;

        int affected;
        await using (var cmd = new SqlCommand(updateSql, conn, tx))
        {
            cmd.Parameters.AddWithValue("@Id", id);
            cmd.Parameters.AddWithValue("@CodigoError", request.Code.Trim());
            cmd.Parameters.AddWithValue("@Modelo", request.Model.Trim());
            cmd.Parameters.AddWithValue("@Categoria", request.Category.Trim());
            cmd.Parameters.AddWithValue("@Prioridad", request.Priority.Trim());
            cmd.Parameters.AddWithValue("@Causa", request.Cause.Trim());
            cmd.Parameters.AddWithValue("@Notas", string.IsNullOrWhiteSpace(request.Notes) ? DBNull.Value : request.Notes.Trim());
            cmd.Parameters.AddWithValue("@Now", now);
            affected = await cmd.ExecuteNonQueryAsync();
        }

        if (affected == 0)
        {
            await tx.RollbackAsync();
            return Results.NotFound(new { message = $"Incidencia '{id}' not found." });
        }

        await ReplaceStepsAsync(conn, tx, id, request.Steps);
        await tx.CommitAsync();

        var savedSteps = request.Steps?
            .Select(s => s.Trim())
            .Where(s => !string.IsNullOrEmpty(s))
            .ToList() ?? new List<string>();
        var savedNotes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();

        var dto = new IncidenciaDto(
            id,
            request.Model.Trim(),
            request.Code.Trim(),
            request.Category.Trim(),
            request.Priority.Trim(),
            request.Cause.Trim(),
            savedSteps,
            now.ToString("O"),
            savedNotes
        );

        return Results.Ok(dto);
    }
    catch (Exception ex)
    {
        await tx.RollbackAsync();
        app.Logger.LogError(ex, "Error updating incidencia {Id}", id);
        return Results.Json(new { error = "No se pudo actualizar la incidencia. Inténtelo de nuevo más tarde." }, statusCode: StatusCodes.Status500InternalServerError);
    }
});

app.MapDelete("/api/incidencias/{id}", async (string id) =>
{
    await using var conn = new SqlConnection(RequireConnectionString());
    await conn.OpenAsync();

    const string deleteSql = "DELETE FROM dbo.Incidencias WHERE Id = @Id;";
    await using var cmd = new SqlCommand(deleteSql, conn);
    cmd.Parameters.AddWithValue("@Id", id);

    var affected = await cmd.ExecuteNonQueryAsync();
    return affected == 0
        ? Results.NotFound(new { message = $"Incidencia '{id}' not found." })
        : Results.NoContent();
});

app.MapPost("/api/consultas", async (ConsultaRequest request) =>
{
    await using var conn = new SqlConnection(RequireConnectionString());
    await conn.OpenAsync();

    const string sql = """
        INSERT INTO dbo.HistorialConsultas (IncidenciaId, TerminoBusqueda, ConsultadoEn)
        VALUES (@IncidenciaId, @TerminoBusqueda, SYSUTCDATETIME());
        """;

    await using var cmd = new SqlCommand(sql, conn);
    cmd.Parameters.AddWithValue("@IncidenciaId", string.IsNullOrWhiteSpace(request.IncidenciaId) ? DBNull.Value : request.IncidenciaId.Trim());
    cmd.Parameters.AddWithValue("@TerminoBusqueda", string.IsNullOrWhiteSpace(request.TerminoBusqueda) ? DBNull.Value : request.TerminoBusqueda.Trim());
    await cmd.ExecuteNonQueryAsync();

    return Results.Accepted();
});

app.Run();
