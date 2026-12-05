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
        private readonly UserManager<User> _userManager;

        public OrdersController(IOrderService orderService, UserManager<User> userManager)
        {
            _orderService = orderService;
            _userManager = userManager;
        }

        private int CurrentUserId => int.Parse(_userManager.GetUserId(User)!);

        public IActionResult Index(string? status)
        {
            ViewData["Filter"] = status ?? "all";

            var orders = _orderService.GetWorkshopOrders(CurrentUserId)
                .Select(o => Fill(new OrderRowVM(), o))
                .ToList();

            return View(orders);
        }

        public IActionResult Details(int id)
        {
            var order = _orderService.GetWorkshopOrderDetails(id, CurrentUserId);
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
            vm.DriverName = driver?.User?.FullName;
            vm.DriverPhone = driver?.User?.PhoneNumber ?? "—";
            vm.VehiclePlate = driver?.PlateNumber ?? "—";
            vm.StartedAt = delivery?.StartedAt?.ToLocalTime();
            vm.CompletedAt = order.CompletedAt?.ToLocalTime();
            vm.EscrowNo = $"E-{order.OrderId:D5}";

            return View(vm);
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