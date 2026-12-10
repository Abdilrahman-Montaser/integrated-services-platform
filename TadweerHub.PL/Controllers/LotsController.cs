using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TadweerHub.BLL.Services.Interfaces;
using TadweerHub.DAL.Entities;
using TadweerHub.PL.Constants;
using TadweerHub.PL.ViewModels.Lots;

namespace TadweerHub.PL.Controllers
{
    public class LotsController : Controller
    {
        private readonly ILotService _lotService;
        private readonly IWalletService _walletService;
        private readonly IOrderService _orderService;
        private readonly UserManager<User> _userManager;

        public LotsController(
            ILotService lotService,
            IWalletService walletService,
            IOrderService orderService,
            UserManager<User> userManager)
        {
            _lotService = lotService;
            _walletService = walletService;
            _orderService = orderService;
            _userManager = userManager;
        }

        private int CurrentUserId => int.Parse(_userManager.GetUserId(User)!);


        [HttpGet]
        public async Task<IActionResult> Index(string? material, string? governorate, decimal? maxPrice, string? q)
        {
            var lots = (await _lotService.SearchActiveLotsAsync(material, governorate, maxPrice, q))
                .Select(MapToLotCardVM)
                .ToList();

            ViewBag.Materials = (await _lotService.GetAllMaterialNamesAsync()).ToList();
            ViewBag.Governorates = EgyptianGovernorates.All.ToList();
            ViewBag.SelectedMaterial = material;
            ViewBag.SelectedGov = governorate;
            ViewBag.MaxPrice = maxPrice;
            ViewBag.Query = q;

            return View(lots);
        }

        [HttpGet]
        public async Task<IActionResult> Details(string id)
        {
            var lot = await _lotService.GetLotDetailsByCodeAsync(id);
            if (lot == null) return NotFound();

            decimal walletAvailable = 0m;
            if (User.Identity?.IsAuthenticated == true && User.IsInRole("Workshop"))
            {
                var userIdStr = _userManager.GetUserId(User);
                if (int.TryParse(userIdStr, out int userId))
                {
                    walletAvailable = _walletService.GetWallet(userId).AvailableBalance;
                }
            }

            ViewBag.WalletAvailable = walletAvailable;
            ViewBag.Description = lot.Description;
            ViewBag.PickupAddress = lot.PickupAddress;
            ViewBag.Images = lot.LotImages
                .OrderByDescending(i => i.IsPrimary)
                .ThenBy(i => i.SortOrder)
                .Select(i => i.ImageUrl)
                .ToList();

            return View(MapToLotCardVM(lot));
        }

        [HttpPost]
        [Authorize(Roles = "Workshop")]
        public async Task<IActionResult> Buy(string code, string deliveryAddress)
        {
            try
            {
                await _orderService.PlaceOrderAsync(CurrentUserId, code, deliveryAddress);
                TempData["Success"] = "تم حجز اللوط بنجاح! المبلغ محجوز في الضمان لحين الاستلام.";
                return RedirectToAction("Index", "Orders");
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Details), new { id = code });
            }
        }
        private static LotCardVM MapToLotCardVM(Lot l)
        {
            var images = l.LotImages
                .OrderByDescending(i => i.IsPrimary)
                .ThenBy(i => i.SortOrder)
                .Select(i => i.ImageUrl)
                .Where(url => !string.IsNullOrWhiteSpace(url))
                .ToList();

            return new LotCardVM
            {
                Code = l.LotCode,
                Name = l.Title,
                Material = l.MaterialType?.Name ?? "—",
                Condition = l.Condition ?? "—",
                ColorName = l.ColorName ?? "—",
                ColorHex = l.ColorHex ?? "#C4962C",
                IsLight = (l.ColorHex ?? "").ToUpperInvariant() is "#ECE6D8" or "#C6B186" or "#FFFFFF" or "#F6F1E7",
                WeightKg = l.WeightKg,
                RollsCount = l.RollsCount,
                Price = l.TotalPrice,
                Governorate = l.Governorate ?? "—",
                Factory = l.Factory?.CompanyName ?? "—",
                Status = l.Status.ToString().ToLowerInvariant(),
                ImageUrl = images.FirstOrDefault(),
                Images = images
            };
        }
    }
}