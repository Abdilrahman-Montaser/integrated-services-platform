using Microsoft.AspNetCore.Mvc;
using TadweerHub.PL.Mock;
using TadweerHub.PL.ViewModels.Orders;
using TadweerHub.PL.ViewModels.Wallets;

namespace TadweerHub.PL.Controllers;

public class LotsController : Controller
{
    [HttpGet]
    public IActionResult Index(string? material, string? governorate, decimal? maxPrice, string? q)
    {
        var query = MockData.Lots.Where(l => l.Status == "active");

        if (!string.IsNullOrWhiteSpace(material))
            query = query.Where(l => l.Material == material);

        if (!string.IsNullOrWhiteSpace(governorate))
            query = query.Where(l => l.Governorate == governorate);

        if (maxPrice.HasValue && maxPrice.Value > 0)
            query = query.Where(l => l.Price <= maxPrice.Value);

        if (!string.IsNullOrWhiteSpace(q))
            query = query.Where(l => l.Name.Contains(q, StringComparison.OrdinalIgnoreCase)
                                  || l.Code.Contains(q, StringComparison.OrdinalIgnoreCase)
                                  || l.Factory.Contains(q, StringComparison.OrdinalIgnoreCase));

        ViewBag.Materials = MockData.Lots.Select(l => l.Material).Distinct().ToList();
        ViewBag.Governorates = MockData.Lots.Select(l => l.Governorate).Distinct().ToList();
        ViewBag.SelectedMaterial = material;
        ViewBag.SelectedGov = governorate;
        ViewBag.MaxPrice = maxPrice;
        ViewBag.Query = q;

        return View(query.ToList());
    }

    [HttpGet]
    public IActionResult Details(string id)
    {
        var lot = MockData.Lots.FirstOrDefault(l =>
            string.Equals(l.Code, id, StringComparison.OrdinalIgnoreCase));

        if (lot == null) return NotFound();

        ViewBag.WalletAvailable = MockData.Wallet.Available;
        return View(lot);
    }
}