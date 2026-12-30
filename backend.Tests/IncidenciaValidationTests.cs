using PrintechFixcare.Api;
using PrintechFixcare.Api.Models;

namespace PrintechFixcare.Api.Tests;

public class IncidenciaValidationTests
{
    [Fact]
    public void ValidateRequiredFields_WhenRequestIsNull_ReturnsBodyRequiredError()
    {
        var errors = IncidenciaValidation.ValidateRequiredFields(null);

        Assert.Single(errors);
        Assert.Equal("El cuerpo de la solicitud es requerido.", errors[0]);
    }

    [Fact]
    public void ValidateRequiredFields_WhenAllRequiredFieldsAreMissing_ReturnsAllFiveErrors()
    {
        var request = new IncidenciaRequest(null, "", "", "", "", "", null, null);

        var errors = IncidenciaValidation.ValidateRequiredFields(request);

        Assert.Equal(5, errors.Count);
        Assert.Contains("CodigoError es requerido.", errors);
        Assert.Contains("Modelo es requerido.", errors);
        Assert.Contains("Categoria es requerido.", errors);
        Assert.Contains("Prioridad es requerido.", errors);
        Assert.Contains("Causa es requerido.", errors);
    }

    [Fact]
    public void ValidateRequiredFields_WhenValidWithWhitespacePadding_ReturnsNoErrors()
    {
        var request = new IncidenciaRequest(
            null,
            "  SC542  ",
            "  Ricoh MP C3004  ",
            "  Fusor  ",
            "  Alta  ",
            "  Error de temperatura en unidad fusora  ",
            null,
            null);

        var errors = IncidenciaValidation.ValidateRequiredFields(request);

        Assert.Empty(errors);
    }

    [Fact]
    public void ValidateRequiredFields_WhenFieldsContainOnlyWhitespace_ReturnsErrorsForThoseFields()
    {
        var request = new IncidenciaRequest(
            null,
            "   ",
            "Ricoh MP C3004",
            "Fusor",
            "Alta",
            "\t\n",
            null,
            null);

        var errors = IncidenciaValidation.ValidateRequiredFields(request);

        Assert.Equal(2, errors.Count);
        Assert.Contains("Modelo es requerido.", errors);
        Assert.Contains("Causa es requerido.", errors);
    }
}
