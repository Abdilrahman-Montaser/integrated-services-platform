using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TadweerHub.BLL.Services.Interfaces;
using TadweerHub.DAL.Entities;
using TadweerHub.DAL.Enums;
using TadweerHub.PL.ViewModels.Wallets;

namespace TadweerHub.PL.Controllers;

[Authorize]
public class WalletController : Controller
{
    private readonly IWalletService _walletService;
    private readonly UserManager<User> _userManager;

    public WalletController(IWalletService walletService, UserManager<User> userManager)
    {
        _walletService = walletService;
        _userManager = userManager;
    }
    private int GetCurrentUserId()
    {
        var user = _userManager.GetUserAsync(User).Result;
        return user!.Id;
    }
    [HttpGet]
    public IActionResult Index()
    {
        var wallet = _walletService.GetWallet(GetCurrentUserId());
        var summary = new WalletSummaryVM
        {
            Available = wallet.AvailableBalance,
            Held = wallet.HeldBalance
        };
        ViewBag.Transactions = _walletService.GetTransactions(GetCurrentUserId())
                  .Select(ToVM)
                  .ToList();

        return View(summary);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Deposit(decimal amount)
    {
        {
            try
            {
                _walletService.Deposit(GetCurrentUserId(), amount);
                TempData["Success"] = $"تم شحن {amount:N0} ج.م بنجاح في رصيدك المتاح.";
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction(nameof(Index));
        }
    }
    private static WalletTransactionVM ToVM(WalletTransaction t) => new()
    {
        Date = t.CreatedAt,
        Description = t.Type switch
        {
            TransactionType.Deposit => "شحن رصيد",
            TransactionType.Withdrawal => "سحب رصيد",
            TransactionType.EscrowHold => "حجز ضمان لطلب شراء",
            TransactionType.EscrowRelease => "إفراج الضمان للمصنع",
            TransactionType.Refund => "استرداد مبلغ",
            _ => "حركة"
        },
        OrderNo = t.Order?.OrderNo,
        Amount = t.Amount,
        Status = t.Status switch
        {
            TransactionStatus.Pending => "pending",
            TransactionStatus.Failed => "rejected",
            _ => "completed"
        }
    };
}