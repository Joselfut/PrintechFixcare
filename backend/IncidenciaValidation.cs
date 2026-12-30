using PrintechFixcare.Api.Models;

namespace PrintechFixcare.Api;

public static class IncidenciaValidation
{
    public static List<string> ValidateRequiredFields(IncidenciaRequest? request)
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
}
