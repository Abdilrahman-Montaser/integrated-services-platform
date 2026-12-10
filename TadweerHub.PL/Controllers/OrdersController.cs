using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TadweerHub.BLL.Services.Interfaces;
using TadweerHub.DAL.Entities;
using TadweerHub.DAL.Enums;
using TadweerHub.PL.ViewModels.Orders;

namespace TadweerHub.PL.Controllers
{
    [Authorize(Roles = "Workshop")]
    public class OrdersController : Controller
    {
        private readonly IOrderService _orderService;
        private readonly IDisputeService _disputeService;
        private readonly UserManager<User> _userManager;
        private readonly IWebHostEnvironment _env;

        public OrdersController(
            IOrderService orderService,
            IDisputeService disputeService,
            UserManager<User> userManager,
            IWebHostEnvironment env)
        {
            _orderService = orderService;
            _disputeService = disputeService;
            _userManager = userManager;
            _env = env;
        }

        private int CurrentUserId => int.Parse(_userManager.GetUserId(User)!);

        public async Task<IActionResult> Index(string? status)
        {
            ViewData["Filter"] = status ?? "all";

            var orders = (await _orderService.GetWorkshopOrdersAsync(CurrentUserId))
                .Select(o => Fill(new OrderRowVM(), o))
                .ToList();

            return View(orders);
        }

        public async Task<IActionResult> Details(int id)
        {
            var order = await _orderService.GetWorkshopOrderDetailsAsync(id, CurrentUserId);
            if (order == null) return NotFound();

            var vm = Fill(new OrderDetailsVM(), order);
            var delivery = order.Delivery;
            var driver = delivery?.Driver;

            vm.Workshop = order.Workshop?.WorkshopName ?? "";
            vm.Material = order.Lot.MaterialType?.Name ?? "";
            vm.RollsCount = order.Lot.RollsCount;
            vm.FromAddress = order.Lot.PickupAddress;
            vm.ToAddress = order.DeliveryAddress;
            vm.WeighedKg = delivery?.WeighedKg;
            vm.WeighbridgeImageUrl = delivery?.WeighbridgeImageUrl;
            vm.DriverName = driver?.User?.FullName;
            vm.DriverPhone = driver?.User?.PhoneNumber ?? "—";
            vm.VehiclePlate = driver?.PlateNumber ?? "—";
            vm.StartedAt = delivery?.StartedAt?.ToLocalTime();
            vm.CompletedAt = order.CompletedAt?.ToLocalTime();
            vm.EscrowNo = $"E-{order.OrderId:D5}";

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Cancel(int orderId, string? reason)
        {
            try
            {
                _orderService.CancelOrder(orderId, CurrentUserId, reason);
                TempData["Success"] = "تم إلغاء الطلب وإعادة المبلغ إلى رصيدك.";
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Details), new { id = orderId });
        }

        [HttpPost]
        public async Task<IActionResult> OpenDispute(int orderId, string reason, string description, IFormFile? evidenceFile)
        {
            try
            {
                string? evidenceUrl = null;
                if (evidenceFile != null && evidenceFile.Length > 0)
                {
                    var webRoot = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
                    var folder = Path.Combine(webRoot, "uploads", "disputes");
                    Directory.CreateDirectory(folder);

                    var fileName = $"{Guid.NewGuid()}{Path.GetExtension(evidenceFile.FileName)}";
                    var fullPath = Path.Combine(folder, fileName);

                    using var stream = new FileStream(fullPath, FileMode.Create);
                    await evidenceFile.CopyToAsync(stream);

                    evidenceUrl = $"/uploads/disputes/{fileName}";
                }

                _disputeService.OpenDispute(CurrentUserId, orderId, reason, description, evidenceUrl);
                TempData["Success"] = "تم فتح النزاع وإيقاف تحرير الضمان لحين مراجعة الإدارة.";
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Details), new { id = orderId });
        }

        private static T Fill<T>(T vm, Order o) where T : OrderRowVM
        {
            vm.Id = o.OrderId;
            vm.OrderNo = o.OrderNo;
            vm.LotCode = o.Lot.LotCode;
            vm.LotName = o.Lot.Title;
            vm.ColorHex = o.Lot.ColorHex;
            vm.Factory = o.Lot.Factory?.CompanyName ?? "";
            vm.WeightKg = o.WeightKg;
            vm.LotPrice = o.LotPrice;
            vm.PlatformCommission = o.PlatformCommission;
            vm.DeliveryFee = o.DeliveryFee;
            vm.DistanceKm = o.DistanceKm;
            vm.Total = o.TotalAmount;
            vm.Status = ToStatusKey(o.Status);
            vm.Step = ToStep(o);
            vm.CreatedAt = o.CreatedAt.ToLocalTime();
            vm.DeliveryCode = o.Delivery?.DeliveryCode ?? "";
            vm.WeighbridgeImageUrl = o.Delivery?.WeighbridgeImageUrl;
            return vm;
        }
        private static string ToStatusKey(OrderStatus status) => status switch
        {
            OrderStatus.Paid => "funded",
            OrderStatus.InTransit => "transit",
            OrderStatus.Completed => "completed",
            OrderStatus.Disputed => "disputed",
            _ => "cancelled"
        };

        private static int ToStep(Order o) => o.Status switch
        {
            OrderStatus.Completed => 3,
            OrderStatus.InTransit => 2,
            OrderStatus.Disputed when o.Delivery?.StartedAt != null => 2,
            _ => 1
        };
    }
}