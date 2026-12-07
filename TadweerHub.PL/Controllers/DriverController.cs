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
    public DriverController(IDriverService driverService)
    {
        _driverService = driverService;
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
    public IActionResult ConfirmDelivery(int orderId, string deliveryCode, decimal? weighedKg)
    {
        try
        {
            _driverService.ConfirmDelivery(GetCurrentUserId(), orderId, deliveryCode, weighedKg);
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
            Workshop = o.Workshop?.WorkshopName ?? "",
            // كود التسليم عمداً فاضي: الورشة هي اللي بتدّيه للسائق، مينفعش يظهر له
            DeliveryCode = ""
        };
    }
    }