using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Globalization;
using SIGID.Application.Services.Inventory;
using SIGID.Application.Services.Products;
using SIGID.Application.Exceptions;
using SIGID.Application.Interfaces.Services;
using SIGID.Web.Extensions;
using SIGID.Web.ViewModels;

namespace SIGID.Web.Controllers;

/// <summary>
/// Gestión de productos (HU-05).
/// Flujo: View → Controller → Service (Application) → Repository (Infrastructure) → SQL Server.
/// </summary>
[Authorize]
public class ProductsController : Controller
{
    private readonly IProductService _productService;
    private readonly ICategoryService _categoryService;
    private readonly ISupplierService _supplierService;

    public ProductsController(
        IProductService productService,
        ICategoryService categoryService,
        ISupplierService supplierService)
    {
        _productService = productService;
        _categoryService = categoryService;
        _supplierService = supplierService;
    }

    // GET: /Products?q=arroz
    public async Task<IActionResult> Index(string? q, CancellationToken cancellationToken)
    {
        // La búsqueda se hace en la base de datos (nombre o SKU).
        var search = q?.Trim();
        var products = string.IsNullOrEmpty(search)
            ? await _productService.GetAllAsync(cancellationToken)
            : await _productService.SearchAsync(search, cancellationToken);

        ViewData["SearchTerm"] = search;
        return View(products.Select(ProductViewModel.FromDto).ToList());
    }

    // GET: /Products/Details/5 — datos, existencias y nivel mínimo (HU-22)
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var model = await LoadDetailsAsync(id, cancellationToken);
        return model is null ? NotFound() : View(model);
    }

    // POST: /Products/UpdateMinimumStock/5 — guarda solo el nivel mínimo
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateMinimumStock(int id, string? minimumStock, CancellationToken cancellationToken)
    {
        var input = minimumStock?.Trim();
        decimal? value = null;
        string? error = null;

        if (!string.IsNullOrEmpty(input))
        {
            // Acepta coma o punto como separador decimal, para poder explicar el error de los decimales.
            if (decimal.TryParse(input.Replace(',', '.'), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var parsed))
                value = parsed;
            else
                error = "El nivel mínimo debe ser un número. Escribe cero o una cantidad mayor.";
        }

        if (error is null)
        {
            var result = await _productService.UpdateMinimumStockAsync(id, value, cancellationToken);
            if (result.IsSuccessful)
            {
                TempData["SuccessMessage"] = result.Message;
                return RedirectToAction(nameof(Details), new { id });
            }

            if (result.StockLevel is null)
                return NotFound();

            error = result.Message;
        }

        // El valor anterior sigue guardado; se muestra el error y el valor escrito.
        var model = await LoadDetailsAsync(id, cancellationToken);
        if (model is null)
            return NotFound();

        model.MinimumStockInput = input;
        model.MinimumStockError = error;
        return View(nameof(Details), model);
    }

    // GET: /Products/Create
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var model = new ProductViewModel();
        await LoadOptionsAsync(model, cancellationToken);
        return View(model);
    }

    // POST: /Products/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProductViewModel model, CancellationToken cancellationToken)
    {
        FixMinimumStockMessage(model);
        if (ModelState.IsValid)
        {
            try
            {
                await _productService.CreateAsync(model.ToDto(), cancellationToken);
                TempData["SuccessMessage"] = $"Producto \"{model.Name.Trim()}\" registrado correctamente.";
                return RedirectToAction(nameof(Index));
            }
            catch (BusinessException ex)
            {
                ModelState.AddBusinessError(ex);
            }
        }

        await LoadOptionsAsync(model, cancellationToken);
        return View(model);
    }

    // GET: /Products/Edit/5
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var product = await _productService.GetByIdAsync(id, cancellationToken);
        if (product is null)
            return NotFound();

        var model = ProductViewModel.FromDto(product);
        await LoadOptionsAsync(model, cancellationToken);
        return View(model);
    }

    // POST: /Products/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ProductViewModel model, CancellationToken cancellationToken)
    {
        if (id != model.Id)
            return BadRequest();

        FixMinimumStockMessage(model);
        if (ModelState.IsValid)
        {
            try
            {
                await _productService.UpdateAsync(model.ToDto(), cancellationToken);
                TempData["SuccessMessage"] = $"Producto \"{model.Name.Trim()}\" actualizado correctamente.";
                return RedirectToAction(nameof(Index));
            }
            catch (BusinessException ex)
            {
                ModelState.AddBusinessError(ex);
            }
        }

        // Las existencias se muestran como referencia; se vuelven a leer de la base de datos.
        var current = await _productService.GetByIdAsync(id, cancellationToken);
        if (current is null)
            return NotFound();

        model.CurrentStock = current.CurrentStock;
        model.StockStatus = current.StockStatus;
        model.IsMinimumStockConfigured = current.IsMinimumStockConfigured;
        await LoadOptionsAsync(model, cancellationToken);
        return View(model);
    }

    private async Task<ProductDetailsViewModel?> LoadDetailsAsync(int id, CancellationToken cancellationToken)
    {
        var product = await _productService.GetByIdAsync(id, cancellationToken);
        if (product is null)
            return null;

        return new ProductDetailsViewModel
        {
            Product = ProductViewModel.FromDto(product),
            StockStatus = StockLevelRules.Classify(product.CurrentStock, product.MinimumStock, product.IsMinimumStockConfigured),
            MinimumStockInput = product.MinimumStock.ToString(CultureInfo.InvariantCulture)
        };
    }

    /// <summary>
    /// Si el nivel mínimo no se pudo convertir a entero (por ejemplo "2,5" o "abc"), muestra un mensaje claro.
    /// </summary>
    private void FixMinimumStockMessage(ProductViewModel model)
    {
        var entry = ModelState[nameof(ProductViewModel.MinimumStock)];
        if (entry is null || entry.Errors.Count == 0 || string.IsNullOrWhiteSpace(entry.AttemptedValue))
            return;

        var attempted = entry.AttemptedValue.Trim().Replace(',', '.');
        if (int.TryParse(attempted, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out _))
            return;

        entry.Errors.Clear();
        var message = decimal.TryParse(attempted, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out _)
            ? UnitOfMeasureRules.WholeNumberMessage(model.UnitOfMeasure)
            : "El nivel mínimo debe ser un número. Escribe cero o una cantidad mayor.";
        ModelState.AddModelError(nameof(ProductViewModel.MinimumStock), message);
    }

    /// <summary>
    /// Carga las categorías y proveedores activos. Si el producto tiene asignado uno inactivo,
    /// también se incluye para no perder la selección al editar.
    /// </summary>
    private async Task LoadOptionsAsync(ProductViewModel model, CancellationToken cancellationToken)
    {
        var categories = await _categoryService.GetAllAsync(cancellationToken);
        model.Categories = categories
            .Where(c => c.IsActive || c.Id == model.CategoryId)
            .Select(c => new SelectListItem(c.IsActive ? c.Name : $"{c.Name} (inactiva)", c.Id.ToString()))
            .ToList();

        var suppliers = await _supplierService.GetAllAsync(cancellationToken);
        model.Suppliers = suppliers
            .Where(s => s.IsActive || s.Id == model.SupplierId)
            .Select(s => new SelectListItem(s.IsActive ? s.Name : $"{s.Name} (inactivo)", s.Id.ToString()))
            .ToList();
    }
}
