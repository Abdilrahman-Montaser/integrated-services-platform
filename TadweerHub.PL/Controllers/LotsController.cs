using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TadweerHub.BLL.Services.Interfaces;
using TadweerHub.DAL.Entities;
using TadweerHub.PL.Mock;

namespace TadweerHub.PL.Controllers;

public class LotsController : Controller
{
    private readonly IOrderService _orderService;
    private readonly IWalletService _walletService;
    private readonly UserManager<User> _userManager;

    public LotsController(IOrderService orderService, IWalletService walletService, UserManager<User> userManager)
    {
        _orderService = orderService;
        _walletService = walletService;
        _userManager = userManager;
    }

    private int CurrentUserId => int.Parse(_userManager.GetUserId(User)!);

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

        // الرصيد الحقيقي من محفظة الورشة
        ViewBag.WalletAvailable = User.IsInRole("Workshop")
            ? _walletService.GetWallet(CurrentUserId).AvailableBalance
            : 0m;

        return View(lot);
    }

    [HttpPost]
    [Authorize(Roles = "Workshop")]
    [ValidateAntiForgeryToken]
    public IActionResult Buy(string code, string deliveryAddress)
    {
        try
        {
            _orderService.PlaceOrder(CurrentUserId, code, deliveryAddress);
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Details), new { id = code });
        }

        // مؤقتاً لحد ما السوق نفسه يقرا من الداتابيز
        var mockLot = MockData.Lots.FirstOrDefault(l => l.Code == code);
        if (mockLot != null) mockLot.Status = "reserved";

        return RedirectToAction("Index", "Orders");
    }
}