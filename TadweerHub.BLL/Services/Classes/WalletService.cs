using TadweerHub.BLL.Services.Interfaces;
using TadweerHub.DAL.Entities;
using TadweerHub.DAL.Enums;
using TadweerHub.DAL.Repositories.Interfaces;
using System.Globalization;

namespace TadweerHub.BLL.Services.Classes
{
    public class WalletService : IWalletService
    {
        private readonly IWalletRepository _walletRepository;
        private readonly IWalletTransactionRepository _transactionRepository;
        private readonly IUserRepository _userRepository;
        private readonly IPaymobService _paymobService;
        private readonly INotificationService _notificationService;

        public WalletService(
            IWalletRepository walletRepository,
            IWalletTransactionRepository transactionRepository,
            IUserRepository userRepository,
            IPaymobService paymobService,
            INotificationService notificationService)
        {
            _walletRepository = walletRepository;
            _transactionRepository = transactionRepository;
            _userRepository = userRepository;
            _paymobService = paymobService;
            _notificationService = notificationService;
        }

        private const decimal MaxDepositAmount = 1_000_000m;
        private const decimal MinWithdrawAmount = 100m;

        public Wallet GetWallet(int userId)
        {
            var wallet = _walletRepository.GetByUserId(userId);
            if (wallet != null)
                return wallet;

            wallet = new Wallet { UserId = userId, AvailableBalance = 0m, HeldBalance = 0m };
            _walletRepository.Add(wallet);
            _walletRepository.Save();
            return wallet;
        }

        public IReadOnlyList<WalletTransaction> GetTransactions(int userId)
        {
            var wallet = GetWallet(userId);
            return _transactionRepository.GetByWalletId(wallet.WalletId).ToList();
        }

        public IReadOnlyList<WalletTransaction> GetPendingWithdrawals()
        {
            return _transactionRepository.GetPendingWithdrawals();
        }

        public async Task<string> InitiatePaymobDepositAsync(int userId, decimal amount)
        {
            var user = _userRepository.GetById(userId);
            if (user == null || user.Role != UserRole.Workshop)
                throw new InvalidOperationException("شحن المحفظة متاح لحسابات الورش فقط.");

            if (amount < 10)
                throw new InvalidOperationException("الحد الأدنى للشحن عبر البطاقة هو 10 ج.م.");
            if (amount > MaxDepositAmount)
                throw new InvalidOperationException("مبلغ الشحن أكبر من الحد المسموح.");

            amount = Math.Round(amount, 2);
            var wallet = GetWallet(userId);

            // تسجيل حركة معلّقة أولاً للحصول على TransactionId
            var tx = new WalletTransaction
            {
                WalletId = wallet.WalletId,
                Type = TransactionType.Deposit,
                Amount = amount,
                Status = TransactionStatus.Pending,
                PaymentMethod = PaymentMethod.Paymob,
                Note = "شحن رصيد عبر بوابة الدفع Paymob",
                CreatedAt = DateTime.UtcNow
            };

            _transactionRepository.Add(tx);
            _transactionRepository.Save();

            try
            {
                return await _paymobService.CreatePaymentUrlAsync(user, tx.TransactionId, amount);
            }
            catch
            {
                tx.Status = TransactionStatus.Failed;
                tx.Note = "فشل بدء عملية الدفع مع Paymob";
                _transactionRepository.Save();
                throw;
            }
        }

        public bool ProcessPaymobCallback(IDictionary<string, string> queryParams, out string message)
        {
            // 1. التحقق الأمني من توقيع Paymob
            if (!_paymobService.VerifyHmac(queryParams))
            {
                message = "فشل التحقق الأمني (HMAC) لعملية الدفع.";
                return false;
            }

            // 2. استخراج رقم حركتنا الداخلية
            if (!queryParams.TryGetValue("merchant_order_id", out var merchantOrderStr) ||
                !int.TryParse(merchantOrderStr, out int transactionId))
            {
                message = "بيانات العملية غير مكتملة.";
                return false;
            }

            var tx = _transactionRepository.GetByIdWithWallet(transactionId);
            if (tx == null)
            {
                message = "عملية الشحن غير موجودة.";
                return false;
            }

            // 3. منع تكرار إضافة الرصيد لو الصفحة اتعملها Refresh
            if (tx.Status == TransactionStatus.Completed)
            {
                message = $"تم تأكيد شحن {tx.Amount:N0} ج.م في محفظتك مسبقاً.";
                return true;
            }

            if (tx.Status != TransactionStatus.Pending)
            {
                message = "هذه العملية غير صالحة أو مرفوضة مسبقاً.";
                return false;
            }

            queryParams.TryGetValue("id", out var paymobTxId);
            queryParams.TryGetValue("success", out var successStr);
            bool isSuccess = string.Equals(successStr, "true", StringComparison.OrdinalIgnoreCase);

            tx.ExternalRef = paymobTxId;

            if (isSuccess)
            {
                if (!queryParams.TryGetValue("amount_cents", out var amountCentsText) ||
                    !decimal.TryParse(amountCentsText, NumberStyles.Number, CultureInfo.InvariantCulture, out var paidCents) ||
                    paidCents / 100m != tx.Amount ||
                    !queryParams.TryGetValue("currency", out var currency) ||
                    !string.Equals(currency, "EGP", StringComparison.OrdinalIgnoreCase))
                {
                    tx.Status = TransactionStatus.Failed;
                    tx.Note = "المبلغ المدفوع لا يطابق مبلغ الشحن المطلوب";
                    _transactionRepository.Save();
                    message = "المبلغ المدفوع أو العملة لا يطابقان عملية الشحن المطلوبة.";
                    return false;
                }

                tx.Status = TransactionStatus.Completed;
                tx.Wallet.AvailableBalance += tx.Amount;

                _notificationService.Send(
                    tx.Wallet.UserId,
                    "تم شحن المحفظة بنجاح",
                    $"تمت إضافة {tx.Amount:N0} ج.م إلى رصيدك المتاح عبر Paymob (مرجع #{paymobTxId}).",
                    "wallet");

                _transactionRepository.Save();

                message = $"تم شحن {tx.Amount:N0} ج.م بنجاح في رصيدك المتاح!";
                return true;
            }
            else
            {
                tx.Status = TransactionStatus.Failed;
                tx.Note = "تم رفض عملية الدفع من البنك أو إلغاؤها";
                _transactionRepository.Save();

                message = "لم تكتمل عملية الدفع أو تم رفض البطاقة.";
                return false;
            }
        }

        public void Withdraw(int userId, decimal amount, PaymentMethod method, string payoutDestination)
        {
            if (amount < MinWithdrawAmount)
                throw new InvalidOperationException($"الحد الأدنى للسحب هو {MinWithdrawAmount:N0} ج.م.");
            if (string.IsNullOrWhiteSpace(payoutDestination) || payoutDestination.Trim().Length > 200)
                throw new InvalidOperationException("اكتب وجهة دفع صحيحة بحد أقصى 200 حرف.");
            if (method == PaymentMethod.Wallet)
                throw new InvalidOperationException("لا يمكن استخدام المحفظة كطريقة سحب.");
            if (method is not (PaymentMethod.BankTransfer or PaymentMethod.VodafoneCash or PaymentMethod.InstaPay))
                throw new InvalidOperationException("طريقة السحب غير مدعومة.");

            amount = Math.Round(amount, 2);
            var wallet = GetWallet(userId);

            if (wallet.AvailableBalance < amount)
                throw new InvalidOperationException("رصيدك المتاح غير كافٍ لإتمام عملية السحب.");

            wallet.AvailableBalance -= amount;
            wallet.HeldBalance += amount;
            _transactionRepository.Add(new WalletTransaction
            {
                WalletId = wallet.WalletId,
                Type = TransactionType.Withdrawal,
                Amount = -amount,
                Status = TransactionStatus.Pending,
                PaymentMethod = method,
                Note = "طلب سحب إلى " + payoutDestination.Trim(),
                CreatedAt = DateTime.UtcNow
            });
            _walletRepository.Save();
        }

        public void ApproveWithdrawal(int transactionId)
        {
            var transaction = _transactionRepository.GetById(transactionId)
                ?? throw new InvalidOperationException("طلب السحب غير موجود.");
            if (transaction.Type != TransactionType.Withdrawal || transaction.Status != TransactionStatus.Pending)
                throw new InvalidOperationException("طلب السحب غير معلّق.");

            var wallet = _walletRepository.GetById(transaction.WalletId)
                ?? throw new InvalidOperationException("المحفظة غير موجودة.");
            wallet.HeldBalance -= Math.Abs(transaction.Amount);
            transaction.Status = TransactionStatus.Completed;
            _transactionRepository.Save();
        }

        public void RejectWithdrawal(int transactionId, string? reason)
        {
            if (string.IsNullOrWhiteSpace(reason))
                throw new InvalidOperationException("يجب إدخال سبب رفض طلب السحب.");

            var transaction = _transactionRepository.GetById(transactionId)
                ?? throw new InvalidOperationException("طلب السحب غير موجود.");
            if (transaction.Type != TransactionType.Withdrawal || transaction.Status != TransactionStatus.Pending)
                throw new InvalidOperationException("طلب السحب غير معلّق.");

            var wallet = _walletRepository.GetById(transaction.WalletId)
                ?? throw new InvalidOperationException("المحفظة غير موجودة.");
            var amount = Math.Abs(transaction.Amount);
            wallet.HeldBalance -= amount;
            wallet.AvailableBalance += amount;
            transaction.Status = TransactionStatus.Failed;
            transaction.Note = $"{transaction.Note} - سبب الرفض: {reason.Trim()}";
            _transactionRepository.Save();
        }
    }
}