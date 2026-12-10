using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TadweerHub.BLL.Services.Interfaces;
using TadweerHub.DAL.Entities;
using TadweerHub.DAL.Enums;
using TadweerHub.PL.Mock;
using TadweerHub.PL.ViewModels.Orders;
using TadweerHub.PL.ViewModels.Wallets;

namespace TadweerHub.PL.Controllers;

[Authorize(Roles = "Driver")]
public class DriverController : Controller
{
    private readonly IDriverService _driverService;
    private readonly IWebHostEnvironment _env;

    public DriverController(IDriverService driverService, IWebHostEnvironment env)
    {
        _driverService = driverService;
        _env = env;
    }
    // رقم المستخدم المسجّل دخول (هو نفسه مفتاح السائق)
    private int GetCurrentUserId()
       => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    [HttpGet]
    public IActionResult Index()
    {
        var userId = GetCurrentUserId();
        var driver = _driverService.GetProfile(userId);

        ViewBag.DriverName = driver.User?.FullName ?? "";
        ViewBag.VehicleType = driver.VehicleType;
        ViewBag.PlateNumber = driver.PlateNumber;
        ViewBag.IsAvailable = driver.IsAvailable;
        ViewBag.AvailableDeliveries = _driverService.GetAvailableDeliveries()
          .Select(ToVM)
          .ToList();

        var mine = _driverService.GetMyDeliveries(userId)
            .Select(ToVM)
            .ToList();

        return View(mine);
    }
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult AcceptDelivery(int orderId)
    {
        try
        {
            _driverService.AcceptDelivery(GetCurrentUserId(), orderId);
            TempData["Success"] = "تم قبول الشحنة وأصبحت ضمن توصيلاتك.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index));
    }
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmDelivery(int orderId, string deliveryCode, decimal? weighedKg, IFormFile? weighbridgeImage)
    {
        try
        {
            string? weighbridgeImageUrl = null;
            if (weighbridgeImage is { Length: > 0 })
            {
                const long maxImageSize = 5 * 1024 * 1024;
                var extension = Path.GetExtension(weighbridgeImage.FileName).ToLowerInvariant();
                var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };

                if (!allowedExtensions.Contains(extension))
                    throw new InvalidOperationException("صورة تذكرة الميزان يجب أن تكون JPG أو JPEG أو PNG أو WEBP.");
                if (weighbridgeImage.Length > maxImageSize)
                    throw new InvalidOperationException("حجم صورة تذكرة الميزان يجب ألا يتجاوز 5 ميجابايت.");

                var webRoot = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
                var folder = Path.Combine(webRoot, "uploads", "weighbridge");
                Directory.CreateDirectory(folder);

                var fileName = $"{Guid.NewGuid():N}{extension}";
                var fullPath = Path.Combine(folder, fileName);
                await using var stream = new FileStream(fullPath, FileMode.CreateNew);
                await weighbridgeImage.CopyToAsync(stream);

                weighbridgeImageUrl = $"/uploads/weighbridge/{fileName}";
            }

            _driverService.ConfirmDelivery(GetCurrentUserId(), orderId, deliveryCode, weighedKg, weighbridgeImageUrl);
            TempData["Success"] = "تم تأكيد التسليم وتحرير المبلغ من الضمان.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index));
    }
    private static OrderRowVM ToVM(Delivery d)
    {
        var o = d.Order;
        return new OrderRowVM
        {
            Id = o.OrderId,
            OrderNo = o.OrderNo,
            LotCode = o.Lot.LotCode,
            LotName = o.Lot.Title,
            ColorHex = o.Lot.ColorHex,
            WeightKg = o.WeightKg,
            LotPrice = o.LotPrice,
            PlatformCommission = o.PlatformCommission,
            DeliveryFee = o.DeliveryFee,
            DistanceKm = o.DistanceKm,
            Total = o.TotalAmount,
            Status = o.Status switch
            {
                OrderStatus.Paid => "funded",
                OrderStatus.InTransit => "transit",
                OrderStatus.Completed => "completed",
                OrderStatus.Disputed => "disputed",
                _ => o.Status.ToString().ToLower()
            },
            Step = o.Status switch
            {
                OrderStatus.Completed => 3,
                OrderStatus.InTransit => 2,
                _ => 1
            },
            CreatedAt = o.CreatedAt,
            Factory = o.Lot.Factory?.CompanyName ?? "",
            FactoryAddress = !string.IsNullOrWhiteSpace(o.Lot.PickupAddress)
                ? o.Lot.PickupAddress
                : o.Lot.Factory?.Address ?? "",
            Workshop = o.Workshop?.WorkshopName ?? "",
            WorkshopAddress = !string.IsNullOrWhiteSpace(o.DeliveryAddress)
                ? o.DeliveryAddress
                : o.Workshop?.Address ?? "",
            MaterialType = o.Lot.MaterialType?.Name ?? "",
            Description = o.Lot.Description ?? "",
            Condition = o.Lot.Condition ?? "",
            RollsCount = o.Lot.RollsCount,
            PickupAddress = o.Lot.PickupAddress ?? "",
            WeighbridgeImageUrl = d.WeighbridgeImageUrl,
            // كود التسليم عمداً فاضي: الورشة هي اللي بتدّيه للسائق، مينفعش يظهر له
            DeliveryCode = ""
        };
    }
    }