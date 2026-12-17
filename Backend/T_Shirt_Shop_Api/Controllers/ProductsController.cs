using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using T_Shirt_Shop_Api.Authorization;
using T_Shirt_Shop_Domain.Features.Admin.Product;
using T_Shirt_Shop_Model.Features.ProductImages;
using T_Shirt_Shop_Model.Features.Products;
using T_Shirt_Shop_Shared;

namespace T_Shirt_Shop_Api.Controllers;

[ApiController]
[Authorize]
[Route("api/admin/products")]
public sealed class ProductsController : ControllerBase
{
    private const long MaxImageBytes = 5 * 1024 * 1024;
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp"
    };

    private readonly IProductService _productService;
    private readonly IWebHostEnvironment _environment;

    public ProductsController(IProductService productService, IWebHostEnvironment environment)
    {
        _productService = productService;
        _environment = environment;
    }

    [Permission("PRODUCT_VIEW")]
    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary(
        [FromQuery] GetProductListSummaryRequestModel request,
        CancellationToken cancellationToken)
    {
        var result = await _productService.GetSummaryAsync(cancellationToken);
        return this.ToActionResult(result);
    }

    [Permission("PRODUCT_VIEW")]
    [HttpGet]
    public async Task<IActionResult> GetPagedList(
        [FromQuery] GetProductsPagedListRequestModel request,
        CancellationToken cancellationToken)
    {
        var result = await _productService.GetPagedListAsync(request, cancellationToken);
        return this.ToActionResult(result);
    }

    [Permission("PRODUCT_VIEW")]
    [HttpGet("detail")]
    public async Task<IActionResult> GetDetail(
        [FromQuery] GetProductRequestModel request,
        CancellationToken cancellationToken)
    {
        var result = await _productService.GetDetailAsync(request, cancellationToken);
        return this.ToActionResult(result);
    }

    [Permission("PRODUCT_CREATE", "PRODUCT_EDIT")]
    [HttpGet("check-similar")]
    public async Task<IActionResult> CheckSimilar(
        [FromQuery] CheckProductNameWarningRequestModel request,
        CancellationToken cancellationToken)
    {
        var result = await _productService.CheckSimilarNameWarningAsync(request, cancellationToken);
        return this.ToActionResult(result);
    }

    [Permission("PRODUCT_CREATE")]
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateProductRequestModel request,
        CancellationToken cancellationToken)
    {
        var actingUserId = User.GetAuthenticatedUserId();
        var result = await _productService.CreateAsync(request, actingUserId, cancellationToken);
        return this.ToActionResult(result);
    }

    [Permission("PRODUCT_EDIT")]
    [HttpPut]
    public async Task<IActionResult> Update(
        [FromBody] UpdateProductRequestModel request,
        CancellationToken cancellationToken)
    {
        var result = await _productService.UpdateAsync(request, cancellationToken);
        return this.ToActionResult(result);
    }

    [Permission("PRODUCT_EDIT")]
    [HttpPost("archive")]
    public async Task<IActionResult> Archive(
        [FromBody] ArchiveProductRequestModel request,
        CancellationToken cancellationToken)
    {
        var actingUserId = User.GetAuthenticatedUserId();
        var result = await _productService.ArchiveAsync(request, actingUserId, cancellationToken);
        return this.ToActionResult(result);
    }

    [Permission("PRODUCT_EDIT")]
    [HttpPost("restore")]
    public async Task<IActionResult> Restore(
        [FromBody] RestoreProductRequestModel request,
        CancellationToken cancellationToken)
    {
        var result = await _productService.RestoreAsync(request, cancellationToken);
        return this.ToActionResult(result);
    }

    [Permission("PRODUCT_DELETE")]
    [HttpPost("delete")]
    public async Task<IActionResult> Delete(
        [FromBody] DeleteProductRequestModel request,
        CancellationToken cancellationToken)
    {
        var actingUserId = User.GetAuthenticatedUserId();
        var result = await _productService.DeleteAsync(request, actingUserId, cancellationToken);
        return this.ToActionResult(result);
    }

    [Permission("PRODUCT_CREATE", "PRODUCT_EDIT")]
    [HttpPost("upload-image")]
    [RequestSizeLimit(MaxImageBytes)]
    public async Task<IActionResult> UploadImage(
        IFormFile? file,
        CancellationToken cancellationToken)
    {
        if (file is null || file.Length <= 0)
        {
            return BadRequest(Result<UploadProductImageResponseModel>.ValidationError("Please choose an image file to upload."));
        }

        if (file.Length > MaxImageBytes)
        {
            return BadRequest(Result<UploadProductImageResponseModel>.ValidationError("Image size must not exceed 5 MB."));
        }

        var extension = Path.GetExtension(file.FileName);
        if (string.IsNullOrWhiteSpace(extension) || !AllowedExtensions.Contains(extension))
        {
            return BadRequest(Result<UploadProductImageResponseModel>.ValidationError("Allowed image formats: JPG, JPEG, PNG, WEBP."));
        }

        var webRoot = string.IsNullOrWhiteSpace(_environment.WebRootPath)
            ? Path.Combine(_environment.ContentRootPath, "wwwroot")
            : _environment.WebRootPath;

        var uploadFolder = Path.Combine(webRoot, "uploads", "products");
        Directory.CreateDirectory(uploadFolder);

        var fileName = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        var fullPath = Path.Combine(uploadFolder, fileName);

        await using (var stream = new FileStream(fullPath, FileMode.Create))
        {
            await file.CopyToAsync(stream, cancellationToken);
        }

        var response = new UploadProductImageResponseModel
        {
            ImageUrl = $"/uploads/products/{fileName}",
            FileName = file.FileName,
            SizeBytes = file.Length
        };

        return Ok(Result<UploadProductImageResponseModel>.Success(response, "Image uploaded successfully."));
    }
}
