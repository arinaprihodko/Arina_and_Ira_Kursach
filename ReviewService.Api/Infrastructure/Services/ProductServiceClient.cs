using System.Net;
using ReviewService.Api.Application.Interfaces;

namespace ReviewService.Api.Infrastructure.Services;

public class ProductServiceClient : IProductValidator
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<ProductServiceClient> _logger;

    public ProductServiceClient(HttpClient httpClient, ILogger<ProductServiceClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
        // ВСТАВЬ СЮДА ПОРТ, НА КОТОРОМ РАБОТАЕТ PRODUCT SERVICE НАПАРНИЦЫ
        // Например: _httpClient.BaseAddress = new Uri("http://localhost:5005/");
    }

    public async Task<bool> ProductExistsAsync(Guid productId)
    {
        try
        {
            // Уточни у напарницы точный путь. Скорее всего, это api/products/{id}
            var response = await _httpClient.GetAsync($"api/products/{productId}");

            if (response.StatusCode == HttpStatusCode.NotFound)
                return false;

            response.EnsureSuccessStatusCode();
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при проверке существования товара {ProductId}", productId);
            // Если сервис товаров упал, лучше запретить создание отзыва (fail-safe)
            return false;
        }
    }
}