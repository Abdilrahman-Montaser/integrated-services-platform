using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TadweerHub.BLL.Services.Interfaces;
using TadweerHub.DAL.Entities;
using TadweerHub.DAL.Enums;
using TadweerHub.DAL.Repositories.Interfaces;
using TadweerHub.PL.ViewModels.Admin;
using TadweerHub.PL.ViewModels.Orders;

namespace TadweerHub.PL.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly IAdminServices _adminServices;
        private readonly ILotService _lotService;
        private readonly IDisputeService _disputeService;
        private readonly IUserRepository _userRepo;
        private readonly IWalletService _walletService;
        private readonly UserManager<User> _userManager;

        public AdminController(
            IAdminServices adminServices,
            ILotService lotService,
            IDisputeService disputeService,
            IUserRepository userRepo,
            UserManager<User> userManager,
            IWalletService walletService
            )
        {
            _adminServices = adminServices;
            _lotService = lotService;
            _disputeService = disputeService;
            _userRepo = userRepo;
            _userManager = userManager;
            _walletService = walletService;
        }

        [HttpGet]
        public async Task<IActionResult> Dashboard()
        {
            var orders = _adminServices.GetDashboardOrders();
            ViewBag.ActiveLotsCount = (await _lotService.SearchActiveLotsAsync(null, null, null, null)).Count;

            var orderRows = orders.Select(o => new OrderRowVM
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
            }).ToList();

            ViewBag.FactoriesCount = _userRepo.GetByRole(UserRole.Factory).Count(u => u.Status == UserStatus.Active);
            ViewBag.WorkshopsCount = _userRepo.GetByRole(UserRole.Workshop).Count(u => u.Status == UserStatus.Active);
            ViewBag.DriversCount = _userRepo.GetByRole(UserRole.Driver).Count(u => u.Status == UserStatus.Active);
            ViewBag.PendingWithdrawals = _walletService.GetPendingWithdrawals();

            return View(orderRows);
        }

        [HttpGet]
        public IActionResult Accounts()
        {
            var pending = _adminServices.GetPendingAccounts();

            var model = pending.Select(r =>
            {
                var roleKey = r.User.Role.ToString().ToLowerInvariant();
                var docs = r.Documents.Select(d => new DocumentItemVM
                {
                    DocType = d.DocType ?? "",
                    FileUrl = d.FileUrl ?? ""
                }).ToList();

                string? missing = r.User.Role switch
                {
                    UserRole.Factory when docs.Count < 2 =>
                        !docs.Any(d => d.DocType.Contains("سجل")) ? "السجل التجاري" : "البطاقة الضريبية",
                    UserRole.Driver when docs.Count < 2 =>
                        !docs.Any(d => d.DocType.Contains("قيادة")) ? "رخصة القيادة" : "رخصة المركبة",
                    UserRole.Workshop when docs.Count < 1 => "بطاقة الرقم القومي",
                    _ => null
                };

                return new PendingAccountVM
                {
                    Id = r.RequestId,
                    Name = r.User.FullName,
                    Role = roleKey,
                    Governorate = _adminServices.GetUserGovernorate(r.User),
                    Documents = docs,
                    MissingDocument = missing,
                    SubmittedAt = r.SubmittedAt.ToLocalTime()
                };
            }).ToList();

            return View(model);
        }

        [HttpPost]
        public IActionResult Approve(int id)
        {
            _adminServices.ApproveAccount(id);
            TempData["Success"] = "تم قبول الحساب وتفعيله بنجاح.";
            return RedirectToAction(nameof(Accounts));
        }

        [HttpPost]
        public IActionResult Reject(int id)
        {
            _adminServices.RejectAccount(id);
            TempData["Success"] = "تم رفض طلب الحساب.";
            return RedirectToAction(nameof(Accounts));
        }

        [HttpGet]
        public IActionResult Disputes()
        {
            var disputes = _disputeService.GetAllDisputes();
            return View(disputes);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ApproveWithdrawal(int transactionId)
        {
            try
            {
                _walletService.ApproveWithdrawal(transactionId);
                TempData["Success"] = "تم اعتماد طلب السحب.";
            }
            catch (InvalidOperationException ex) { TempData["Error"] = ex.Message; }
            return RedirectToAction(nameof(Dashboard));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult RejectWithdrawal(int transactionId, string? reason)
        {
            try
            {
                _walletService.RejectWithdrawal(transactionId, reason);
                TempData["Success"] = "تم رفض طلب السحب وإعادة المبلغ للمحفظة.";
            }
            catch (InvalidOperationException ex) { TempData["Error"] = ex.Message; }
            return RedirectToAction(nameof(Dashboard));
        }

        [HttpPost]
        public IActionResult ResolveDispute(int disputeId, bool refundWorkshop, string? resolutionNote)
        {
            try
            {
                int adminId = int.Parse(_userManager.GetUserId(User)!);
                _disputeService.ResolveDispute(adminId, disputeId, refundWorkshop, resolutionNote);
                TempData["Success"] = refundWorkshop
                    ? "تم قبول النزاع ورد إجمالي المبلغ لمحفظة الورشة."
                    : "تم رفض النزاع وتحرير مستحقات المصنع والسائق.";
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Disputes));
        }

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
    }
}