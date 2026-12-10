using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using TadweerHub.BLL.Services.Interfaces;
using TadweerHub.DAL.Entities;
using TadweerHub.DAL.Enums;
using TadweerHub.PL.ViewModels.Factory;
using TadweerHub.PL.ViewModels.Lots;
using TadweerHub.PL.ViewModels.Orders;

namespace TadweerHub.PL.Controllers
{
    [Authorize(Roles = "Factory")]
    public class FactoryController : Controller
    {
        private readonly IFactoryService _factoryService;
        private readonly UserManager<User> _userManager;
        private readonly IWebHostEnvironment _env;

        public FactoryController(
            IFactoryService factoryService,
            UserManager<User> userManager,
            IWebHostEnvironment env)
        {
            _factoryService = factoryService;
            _userManager = userManager;
            _env = env;
        }

        private int GetCurrentUserId() => int.Parse(_userManager.GetUserId(User)!);

        // 1. لوحة المصنع
        [HttpGet]
        public IActionResult Dashboard()
        {
            int userId = GetCurrentUserId();
            var lots = _factoryService.GetMyLots(userId);
            var orders = _factoryService.GetMyOrders(userId);
            var factory = _factoryService.GetProfile(userId);

            ViewBag.FactoryName = factory.CompanyName ?? "المصنع";
            ViewBag.FactoryGov = factory.Governorate ?? "";
            ViewBag.LotsCount = lots.Count;
            ViewBag.ActiveLots = lots.Count(l => l.Status == LotStatus.Active);
            ViewBag.TotalSales = orders
                .Where(o => o.Status == OrderStatus.Completed)
                .Sum(o => o.LotPrice - o.PlatformCommission);
            ViewBag.PendingPayout = orders
                .Where(o => o.Status is OrderStatus.Paid or OrderStatus.InTransit)
                .Sum(o => o.LotPrice - o.PlatformCommission);
            ViewBag.SavedKg = orders
                .Where(o => o.Status == OrderStatus.Completed)
                .Sum(o => o.WeightKg);

            var orderRows = orders.Select(MapToOrderRowVM).ToList();
            return View(orderRows);
        }

        // 2. لوطاتي
        [HttpGet]
        public IActionResult Lots()
        {
            int userId = GetCurrentUserId();
            var factory = _factoryService.GetProfile(userId);
            var lots = _factoryService.GetMyLots(userId);

            ViewBag.FactoryName = factory.CompanyName ?? "المصنع";

            var model = lots.Select(l =>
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
                    ColorHex = l.ColorHex ?? "#2F5D3A",
                    IsLight = IsLightColor(l.ColorHex),
                    WeightKg = l.WeightKg,
                    RollsCount = l.RollsCount,
                    Price = l.TotalPrice,
                    Governorate = l.Governorate ?? factory.Governorate ?? "—",
                    Factory = factory.CompanyName ?? "—",
                    Status = MapLotStatus(l.Status),
                    ImageUrl = images.FirstOrDefault(),
                    Images = images
                };
            }).ToList();

            return View(model);
        }

        // 3. فورم إضافة لوط جديد (GET)
        [HttpGet]
        public IActionResult CreateLot()
        {
            var factory = _factoryService.GetProfile(GetCurrentUserId());
            PopulateMaterialTypes();

            return View(new CreateLotVM
            {
                Governorate = factory.Governorate ?? "القاهرة",
                PickupAddress = factory.Address,
                ColorHex = "#2F5D3A",
                Condition = "بواقي قص — جديد"
            });
        }

        // 4. حفظ اللوط والصور في الداتابيز (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateLot(CreateLotVM model, string? submitAction)
        {
            if (!ModelState.IsValid)
            {
                PopulateMaterialTypes();
                return View(model);
            }

            try
            {
                var imageUrls = await SaveLotImagesAsync(model.Images);
                bool publishNow = !string.Equals(submitAction, "draft", StringComparison.OrdinalIgnoreCase);

                var lot = new Lot
                {
                    Title = model.Title.Trim(),
                    MaterialTypeId = model.MaterialTypeId,
                    WeightKg = model.WeightKg,
                    RollsCount = model.RollsCount,
                    TotalPrice = model.TotalPrice,
                    ColorName = model.ColorName?.Trim() ?? "",
                    ColorHex = string.IsNullOrWhiteSpace(model.ColorHex) ? "#2F5D3A" : model.ColorHex,
                    Condition = model.Condition?.Trim() ?? "بواقي قص — جديد",
                    Governorate = model.Governorate?.Trim() ?? "",
                    PickupAddress = model.PickupAddress?.Trim() ?? "",
                    Description = model.Description?.Trim()
                };

                _factoryService.CreateLot(GetCurrentUserId(), lot, publishNow, imageUrls);

                TempData["Success"] = publishNow
                    ? "تم نشر اللوط في السوق بنجاح."
                    : "تم حفظ اللوط كمسودة بنجاح.";

                return RedirectToAction(nameof(Lots));
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                PopulateMaterialTypes();
                return View(model);
            }
        }

        // 5. نشر مسودة في السوق
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult PublishLot(string code)
        {
            try
            {
                _factoryService.PublishLot(GetCurrentUserId(), code);
                TempData["Success"] = $"تم نشر اللوط {code} في السوق بنجاح.";
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Lots));
        }

        // 6. طلبات لوطات المصنع
        [HttpGet]
        public IActionResult Orders()
        {
            var orders = _factoryService.GetMyOrders(GetCurrentUserId());
            var model = orders.Select(MapToOrderRowVM).ToList();
            return View(model);
        }

        // ---------- Helpers ----------
        private void PopulateMaterialTypes()
        {
            var materials = _factoryService.GetAllMaterialTypes();
            ViewBag.MaterialTypes = new SelectList(materials, "MaterialTypeId", "Name");
        }

        private async Task<List<string>> SaveLotImagesAsync(List<IFormFile>? files)
        {
            var urls = new List<string>();
            if (files == null || files.Count == 0) return urls;

            var folder = Path.Combine(_env.WebRootPath, "uploads", "lots");
            Directory.CreateDirectory(folder);

            foreach (var file in files.Where(f => f.Length > 0))
            {
                var ext = Path.GetExtension(file.FileName);
                var fileName = $"{Guid.NewGuid()}{ext}";
                var fullPath = Path.Combine(folder, fileName);

                using var stream = new FileStream(fullPath, FileMode.Create);
                await file.CopyToAsync(stream);

                urls.Add($"/uploads/lots/{fileName}");
            }

            return urls;
        }

        private static bool IsLightColor(string? hex)
        {
            if (string.IsNullOrWhiteSpace(hex)) return false;
            return hex.ToUpperInvariant() is "#ECE6D8" or "#C6B186" or "#FFFFFF" or "#F6F1E7";
        }

        private static OrderRowVM MapToOrderRowVM(Order o) => new()
        {
            Id = o.OrderId,
            OrderNo = o.OrderNo,
            LotCode = o.Lot?.LotCode ?? "—",
            LotName = o.Lot?.Title ?? "—",
            ColorHex = o.Lot?.ColorHex ?? "#C4962C",
            WeightKg = o.WeightKg,
            LotPrice = o.LotPrice,
            PlatformCommission = o.PlatformCommission,
            DeliveryFee = o.DeliveryFee,
            DistanceKm = o.DistanceKm,
            Total = o.TotalAmount,
            Status = MapOrderStatus(o.Status),
            Step = o.Status switch
            {
                OrderStatus.Completed => 3,
                OrderStatus.InTransit or OrderStatus.Disputed => 2,
                _ => 1
            },
            CreatedAt = o.CreatedAt,
            Factory = o.Lot?.Factory?.CompanyName ?? "—",
            Workshop = o.Workshop?.WorkshopName ?? "—",
            DriverName = o.Delivery?.Driver?.User?.FullName,
            DeliveryCode = o.Delivery?.DeliveryCode ?? ""
        };

        private static string MapOrderStatus(OrderStatus status) => status switch
        {
            OrderStatus.Paid => "funded",
            OrderStatus.InTransit => "transit",
            OrderStatus.Completed => "completed",
            OrderStatus.Disputed => "disputed",
            OrderStatus.Refunded => "rejected",
            OrderStatus.Cancelled => "cancelled",
            _ => "pending"
        };

        private static string MapLotStatus(LotStatus status) => status switch
        {
            LotStatus.Draft => "draft",
            LotStatus.Active => "active",
            LotStatus.Reserved => "reserved",
            LotStatus.Sold => "sold",
            _ => "pending"
        };
    }
}