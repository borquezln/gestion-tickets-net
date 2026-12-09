using Microsoft.AspNetCore.Http;

namespace GestionTickets.Api.Contracts;

/// <summary>
/// Builds the canonical API error response and writes it through the same
/// minimal-API JSON options used by successful responses.
/// </summary>
public static class ApiErrorFactory
{
    private const string ErrorType = "about:blank";

    public static ErrorResponse Create(
        HttpContext context,
        int status,
        string code,
        string detail,
        IReadOnlyDictionary<string, string[]>? errors = null) =>
        new(
            ErrorType,
            TitleFor(code, status),
            status,
            detail,
            code,
            errors,
            context.TraceIdentifier,
            DateTimeOffset.UtcNow);

    public static IResult Result(
        HttpContext context,
        int status,
        string code,
        string detail,
        IReadOnlyDictionary<string, string[]>? errors = null) =>
        Results.Json(
            Create(context, status, code, detail, errors),
            statusCode: status);

    public static ErrorResponse FromStatus(HttpContext context, int status)
    {
        // §4.3 only defines domain codes. Transport errors without a domain
        // code use the standard HTTP reason phrase instead of an invented code.
        var (code, detail) = status switch
        {
            StatusCodes.Status400BadRequest => (
                "VALIDATION_ERROR",
                "La solicitud no es válida."),
            StatusCodes.Status401Unauthorized => (
                "AUTH_SESSION_EXPIRED",
                "La sesión no existe o expiró."),
            StatusCodes.Status403Forbidden => (
                "AUTH_FORBIDDEN",
                "No tiene permiso para realizar esta operación."),
            StatusCodes.Status404NotFound => (
                "NOT_FOUND",
                "El recurso solicitado no existe."),
            StatusCodes.Status405MethodNotAllowed => (
                "METHOD_NOT_ALLOWED",
                "El método HTTP no está permitido para este recurso."),
            StatusCodes.Status409Conflict => (
                "CONFLICT",
                "La solicitud entra en conflicto con el estado actual del recurso."),
            StatusCodes.Status413PayloadTooLarge => (
                "PAYLOAD_TOO_LARGE",
                "El contenido de la solicitud supera el tamaño permitido."),
            StatusCodes.Status415UnsupportedMediaType => (
                "UNSUPPORTED_MEDIA_TYPE",
                "El tipo de contenido de la solicitud no está soportado."),
            StatusCodes.Status422UnprocessableEntity => (
                "VALIDATION_ERROR",
                "Los datos de la solicitud no son válidos."),
            StatusCodes.Status429TooManyRequests => (
                "AUTH_RATE_LIMITED",
                "Se superó el límite de solicitudes."),
            StatusCodes.Status500InternalServerError => (
                "INTERNAL_SERVER_ERROR",
                "Se produjo un error interno."),
            StatusCodes.Status503ServiceUnavailable => (
                "SERVICE_UNAVAILABLE",
                "El servicio o almacenamiento no está disponible temporalmente."),
            _ when status >= StatusCodes.Status500InternalServerError => (
                "INTERNAL_SERVER_ERROR",
                "Se produjo un error interno."),
            _ => (
                "VALIDATION_ERROR",
                "No se pudo completar la solicitud.")
        };

        return Create(context, status, code, detail);
    }

    public static async Task WriteAsync(HttpContext context, ErrorResponse error)
    {
        context.Response.StatusCode = error.Status;
        await Results.Json(error, statusCode: error.Status).ExecuteAsync(context);
    }

    private static string TitleFor(string code, int status) =>
        code switch
        {
            "AUTH_INVALID_CREDENTIALS" => "Credenciales inválidas",
            "AUTH_SESSION_EXPIRED" => "Sesión no válida",
            "AUTH_RATE_LIMITED" => "Demasiadas solicitudes",
            "AUTH_FORBIDDEN" => "Acceso denegado",
            "CSRF_VALIDATION_FAILED" => "Validación CSRF fallida",
            "VALIDATION_ERROR" => "Solicitud inválida",
            "NOT_FOUND" => "Recurso no encontrado",
            "METHOD_NOT_ALLOWED" => "Método no permitido",
            "CONFLICT" => "Conflicto",
            "UNSUPPORTED_MEDIA_TYPE" => "Tipo de contenido no soportado",
            "PAYLOAD_TOO_LARGE" => "Contenido demasiado grande",
            "INTERNAL_SERVER_ERROR" => "Error interno",
            "SERVICE_UNAVAILABLE" => "Servicio no disponible",
            _ => status switch
            {
                StatusCodes.Status400BadRequest => "Solicitud inválida",
                StatusCodes.Status404NotFound => "Recurso no encontrado",
                StatusCodes.Status405MethodNotAllowed => "Método no permitido",
                StatusCodes.Status409Conflict => "Conflicto",
                StatusCodes.Status413PayloadTooLarge => "Contenido demasiado grande",
                StatusCodes.Status415UnsupportedMediaType => "Tipo de contenido no soportado",
                StatusCodes.Status503ServiceUnavailable => "Servicio no disponible",
                _ when status >= StatusCodes.Status500InternalServerError => "Error interno",
                _ => "Solicitud inválida"
            }
        };
}
