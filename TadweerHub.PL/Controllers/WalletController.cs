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

    private int GetCurrentUserId() => int.Parse(_userManager.GetUserId(User)!);

    [HttpGet]
    public IActionResult Index()
    {
        int userId = GetCurrentUserId();
        var wallet = _walletService.GetWallet(userId);
        var summary = new WalletSummaryVM
        {
            Available = wallet.AvailableBalance,
            Held = wallet.HeldBalance
        };
        var walletTransactions = _walletService.GetTransactions(userId);
        ViewBag.Transactions = walletTransactions.Select(ToVM).ToList();
        ViewBag.Withdrawals = walletTransactions
            .Where(t => t.Type == TransactionType.Withdrawal)
            .Select(ToVM)
            .ToList();

        return View(summary);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Workshop")]
    public async Task<IActionResult> Deposit(decimal amount)
    {
        try
        {
            var paymentUrl = await _walletService.InitiatePaymobDepositAsync(GetCurrentUserId(), amount);
            return Redirect(paymentUrl);
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult PaymobCallback()
    {
        var queryDict = Request.Query.ToDictionary(
            k => k.Key,
            v => v.Value.ToString());

        bool ok = _walletService.ProcessPaymobCallback(queryDict, out string message);
        TempData[ok ? "Success" : "Error"] = message;

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Workshop,Factory,Driver,Admin")]
    public IActionResult Withdraw(decimal amount, PaymentMethod method, string payoutDestination)
    {
        try
        {
            _walletService.Withdraw(GetCurrentUserId(), amount, method, payoutDestination);
            TempData["Success"] = $"تم تقديم طلب سحب {amount:N0} ج.م للمراجعة.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index));
    }

    private static WalletTransactionVM ToVM(WalletTransaction t)
    {
        var note = t.Note ?? "";
        var rejectionMarker = " - سبب الرفض:";
        var rejectionIndex = note.IndexOf(rejectionMarker, StringComparison.Ordinal);
        var destinationText = rejectionIndex >= 0 ? note[..rejectionIndex] : note;

        return new WalletTransactionVM
        {
            Date = t.CreatedAt.ToLocalTime(),
            Description = !string.IsNullOrWhiteSpace(t.Note)
                ? t.Note
                : t.Type switch
                {
                    TransactionType.Deposit => "شحن رصيد",
                    TransactionType.Withdrawal => "سحب رصيد",
                    TransactionType.EscrowHold => "حجز ضمان لطلب شراء",
                    TransactionType.EscrowRelease => "إفراج الضمان",
                    TransactionType.Refund => "استرداد مبلغ",
                    _ => "حركة مالية"
                },
            OrderNo = t.Order?.OrderNo,
            Amount = t.Amount,
            Status = t.Status switch
            {
                TransactionStatus.Pending => "pending",
                TransactionStatus.Failed => "rejected",
                _ => "completed"
            },
            Method = t.PaymentMethod.ToString(),
            Destination = destinationText.StartsWith("طلب سحب إلى ", StringComparison.Ordinal)
                ? destinationText["طلب سحب إلى ".Length..]
                : "",
            RejectionReason = rejectionIndex >= 0
                ? note[(rejectionIndex + rejectionMarker.Length)..].Trim()
                : null
        };
    }
}