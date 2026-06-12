# Engineering-test
#Solution of engineering test 
        if (category == ConversionCategory.Temperature)
        {
            targetValue = HandleTemperatureConversion(fromUnit, toUnit, value);
        }
        else
        {
            if (!_multipliersRegistry.TryGetValue(category, out var registry))
                throw new ArgumentException($"Category '{category}' is not supported.");

            if (!registry.TryGetValue(fromUnit, out var fromFactor) || !registry.TryGetValue(toUnit, out var toFactor))
                throw new ArgumentException($"Unsupported unit mapping from '{fromUnit}' to '{toUnit}' in category '{category}'.");

            // Structural O(N) Algorithm: Convert input to Base Unit, then scale out to Target Unit
            double valueInBaseUnit = value * fromFactor;
            targetValue = valueInBaseUnit / toFactor;
        }

        return new ConversionResult
        {
            SourceValue = value,
            FromUnit = fromUnit.ToUpperInvariant(),
            TargetValue = Math.Round(targetValue, 6),
            ToUnit = toUnit.ToUpperInvariant(),
            Category = category
        };
    }

    private static double HandleTemperatureConversion(string from, string to, double val)
    {
        string f = from.ToUpperInvariant();
        string t = to.ToUpperInvariant();

        if (f == t) return val;

        // Step 1: Normalize down to standard Celsius base
        double celsius = f switch
        {
            "C" => val,
            "F" => (val - 32) * 5 / 9,
            "K" => val - 273.15,
            _ => throw new ArgumentException($"Unsupported temperature unit source: {from}")
        };

        // Step 2: Scale from Celsius base out to final target
        return t switch
        {
            "C" => celsius,
            "F" => (celsius * 9 / 5) + 32,
            "K" => celsius + 273.15,
            _ => throw new ArgumentException($"Unsupported temperature unit target: {to}")
        };
    }
}

#endregion

#region API Layer (REST Web Controllers)

[ApiController]
[Route("api/[controller]")]
public class ConversionController : ControllerBase
{
    private readonly IConversionService _conversionService;

    public ConversionController(IConversionService conversionService)
    {
        _conversionService = conversionService;
    }

    [HttpGet("convert")]
    [ProducesResponseType(typeof(ConversionResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public IActionResult ConvertUnits(
        [FromQuery] ConversionCategory category,
        [FromQuery] string fromUnit,
        [FromQuery] string toUnit,
        [FromQuery] double value)
    {
        if (string.IsNullOrWhiteSpace(fromUnit) || string.IsNullOrWhiteSpace(toUnit))
        {
            return BadRequest(new { error = "Units cannot be empty or whitespace strings." });
        }

        try
        {
            var result = _conversionService.Convert(category, fromUnit, toUnit, value);
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("units/{category}")]
    [ProducesResponseType(typeof(IEnumerable<string>), StatusCodes.Status200OK)]
    public IActionResult GetUnits(ConversionCategory category)
    {
        var units = _conversionService.GetSupportedUnits(category);
        return Ok(units);
    }
}

#endregion
