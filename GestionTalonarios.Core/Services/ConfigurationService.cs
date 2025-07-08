using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Globalization;

namespace GestionTalonarios.Core.Services
{
    public interface IConfigurationService
    {
        decimal GetDefaultUnitPrice();
    }

    public class ConfigurationService : IConfigurationService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<ConfigurationService> _logger;

        public ConfigurationService(IConfiguration configuration, ILogger<ConfigurationService> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public decimal GetDefaultUnitPrice()
        {
            try
            {
                var priceSection = _configuration.GetSection("AppSettings:DefaultUnitPrice");
                
                if (priceSection.Exists() && decimal.TryParse(priceSection.Value, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal defaultPrice))
                {
                    if (defaultPrice <= 0)
                    {
                        _logger.LogWarning("DefaultUnitPrice in configuration is <= 0, using fallback value 350.0");
                        return 350.0m;
                    }

                    _logger.LogDebug($"Using configured DefaultUnitPrice: {defaultPrice}");
                    return defaultPrice;
                }
                else
                {
                    _logger.LogWarning("DefaultUnitPrice not found in configuration, using fallback value 350.0");
                    return 350.0m;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error reading DefaultUnitPrice from configuration, using fallback value 350.0");
                return 350.0m;
            }
        }
    }
}