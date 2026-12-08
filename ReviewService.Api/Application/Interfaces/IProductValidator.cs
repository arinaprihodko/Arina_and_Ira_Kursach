namespace ReviewService.Api.Application.Interfaces;

public interface IProductValidator
{
    Task<bool> ProductExistsAsync(Guid productId);
}