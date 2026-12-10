using TadweerHub.BLL.Services.Interfaces;
using TadweerHub.BLL.Settings;
using TadweerHub.DAL.Entities;
using TadweerHub.DAL.Enums;
using TadweerHub.DAL.Repositories.Interfaces;

namespace TadweerHub.BLL.Services.Classes
{
    public class DisputeService : IDisputeService
    {
        private readonly IDisputeRepository _disputeRepo;
        private readonly IOrderRepository _orderRepo;
        private readonly IWalletRepository _walletRepo;
        private readonly IWalletTransactionRepository _transactionRepo;
        private readonly IUserRepository _userRepo;
        private readonly INotificationService _notificationService;
        private readonly PlatformSettings _platformSettings;

        public DisputeService(
            IDisputeRepository disputeRepo,
            IOrderRepository orderRepo,
            IWalletRepository walletRepo,
            IWalletTransactionRepository transactionRepo,
            IUserRepository userRepo,
            INotificationService notificationService,
            PlatformSettings platformSettings)
        {
            _disputeRepo = disputeRepo;
            _orderRepo = orderRepo;
            _walletRepo = walletRepo;
            _transactionRepo = transactionRepo;
            _userRepo = userRepo;
            _notificationService = notificationService;
            _platformSettings = platformSettings;
        }

        public void OpenDispute(int workshopUserId, int orderId, string reason, string description, string? evidenceUrl)
        {
            if (string.IsNullOrWhiteSpace(reason) || string.IsNullOrWhiteSpace(description))
                throw new InvalidOperationException("يرجى تحديد سبب النزاع ووصف المشكلة بالتفصيل.");

            var order = _orderRepo.GetDetailsById(orderId)
                ?? throw new InvalidOperationException("الطلب غير موجود.");

            if (order.WorkshopId != workshopUserId)
                throw new InvalidOperationException("غير مصرح لك بفتح نزاع على هذا الطلب.");

            if (order.Status is not (OrderStatus.Paid or OrderStatus.InTransit))
                throw new InvalidOperationException("يمكن فتح نزاع فقط للطلبات الجارية قبل تأكيد التسليم.");

            if (_disputeRepo.GetByOrderId(orderId) != null)
                throw new InvalidOperationException("يوجد نزاع مسجل بالفعل على هذا الطلب.");

            var dispute = new Dispute
            {
                OrderId = orderId,
                RaisedByUserId = workshopUserId,
                Reason = reason.Trim(),
                Description = description.Trim(),
                EvidenceUrl = evidenceUrl,
                Status = DisputeStatus.Open,
                CreatedAt = DateTime.UtcNow
            };

            order.Status = OrderStatus.Disputed;

            _disputeRepo.Add(dispute);
            _disputeRepo.Save();

            // إرسال إشعارات للمصنع وحساب المنصة/الإدارة
            _notificationService.Send(
                order.Lot.FactoryId,
                "تم فتح نزاع على طلب",
                $"فتحت الورشة نزاعاً على الطلب {order.OrderNo} بسبب: {dispute.Reason}",
                "dispute");

            var platformAdmin = _userRepo.GetByEmail(_platformSettings.CommissionWalletEmail)
                ?? throw new InvalidOperationException($"حساب منصة الإدارة بالبريد {_platformSettings.CommissionWalletEmail} غير موجود.");

            _notificationService.Send(
                platformAdmin.Id,
                "نزاع جديد يحتاج مراجعة",
                $"تم فتح نزاع على الطلب {order.OrderNo} ({order.Lot.Title}) بقيمة {order.TotalAmount:N0} ج.م.",
                "dispute");

            _disputeRepo.Save();
        }

        public List<Dispute> GetAllDisputes()
        {
            return _disputeRepo.GetAllWithDetails();
        }

        public void ResolveDispute(int adminUserId, int disputeId, bool refundWorkshop, string? resolutionNote)
        {
            var dispute = _disputeRepo.GetByIdWithDetails(disputeId)
                ?? throw new InvalidOperationException("النزاع غير موجود.");

            if (dispute.Status != DisputeStatus.Open)
                throw new InvalidOperationException("تم الفصل في هذا النزاع مسبقاً.");

            var order = dispute.Order;
            var now = DateTime.UtcNow;

            if (_transactionRepo.HasEscrowSettled(order.OrderId))
                throw new InvalidOperationException("تمت تسوية الضمان للطلب ده قبل كده.");

            var workshopWallet = _walletRepo.GetByUserId(order.WorkshopId)
                ?? throw new InvalidOperationException("محفظة الورشة غير موجودة.");

            // فك الحجز من محفظة الورشة في الحالتين
            workshopWallet.HeldBalance -= order.TotalAmount;

            if (refundWorkshop)
            {
                // الحكم لصالح الورشة: رد إجمالي المبلغ (سعر اللوط + التوصيل) للورشة
                workshopWallet.AvailableBalance += order.TotalAmount;
                _transactionRepo.Add(new WalletTransaction
                {
                    WalletId = workshopWallet.WalletId,
                    OrderId = order.OrderId,
                    Type = TransactionType.Refund,
                    Amount = order.TotalAmount,
                    Status = TransactionStatus.Completed,
                    PaymentMethod = PaymentMethod.Wallet,
                    Note = $"استرداد مبلغ الضمان للطلب {order.OrderNo} بعد قبول النزاع",
                    CreatedAt = now
                });

                order.Status = OrderStatus.Refunded;
                order.Lot.Status = LotStatus.Active; // إعادة اللوط متاحاً في السوق
                dispute.Status = DisputeStatus.ResolvedRefund;

                _notificationService.Send(
                    order.WorkshopId,
                    "تم قبول النزاع ورد المبلغ",
                    $"تمت مراجعة نزاع الطلب {order.OrderNo} وإعادة {order.TotalAmount:N0} ج.م إلى رصيدك المتاح.",
                    "dispute");

                _notificationService.Send(
                    order.Lot.FactoryId,
                    "نتيجة مراجعة النزاع",
                    $"قررت الإدارة رد مبلغ الطلب {order.OrderNo} للورشة بعد مراجعة النزاع.",
                    "dispute");
            }
            else
            {
                // الحكم لصالح المصنع: تحرير ثمن اللوط للمصنع + أجر التوصيل للسائق + العمولة للأدمن
                var factoryWallet = _walletRepo.GetByUserId(order.Lot.FactoryId)
                    ?? throw new InvalidOperationException("محفظة المصنع غير موجودة.");

                decimal factoryNet = order.LotPrice - order.PlatformCommission;
                factoryWallet.AvailableBalance += factoryNet;

                _transactionRepo.Add(new WalletTransaction
                {
                    WalletId = factoryWallet.WalletId,
                    OrderId = order.OrderId,
                    Type = TransactionType.EscrowRelease,
                    Amount = factoryNet,
                    Status = TransactionStatus.Completed,
                    PaymentMethod = PaymentMethod.Wallet,
                    Note = $"تحرير مستحقات الطلب {order.OrderNo} بعد رفض النزاع",
                    CreatedAt = now
                });

                _transactionRepo.Add(new WalletTransaction
                {
                    WalletId = workshopWallet.WalletId,
                    OrderId = order.OrderId,
                    Type = TransactionType.EscrowRelease,
                    Amount = -order.TotalAmount,
                    Status = TransactionStatus.Completed,
                    PaymentMethod = PaymentMethod.Wallet,
                    Note = $"تحرير مبلغ الضمان للمصنع بعد رفض النزاع للطلب {order.OrderNo}",
                    CreatedAt = now
                });

                // أجر التوصيل للسائق (لو تم تعيين سائق) أو رده للورشة لو لم يتم التعيين
                if (order.Delivery?.DriverId is int driverId)
                {
                    var driverWallet = _walletRepo.GetByUserId(driverId);
                    if (driverWallet != null)
                    {
                        driverWallet.AvailableBalance += order.DeliveryFee;
                        _transactionRepo.Add(new WalletTransaction
                        {
                            WalletId = driverWallet.WalletId,
                            OrderId = order.OrderId,
                            Type = TransactionType.EscrowRelease,
                            Amount = order.DeliveryFee,
                            Status = TransactionStatus.Completed,
                            PaymentMethod = PaymentMethod.Wallet,
                            Note = $"أجر توصيل الطلب {order.OrderNo}",
                            CreatedAt = now
                        });
                    }
                }
                else
                {
                    workshopWallet.AvailableBalance += order.DeliveryFee;
                    _transactionRepo.Add(new WalletTransaction
                    {
                        WalletId = workshopWallet.WalletId,
                        OrderId = order.OrderId,
                        Type = TransactionType.Refund,
                        Amount = order.DeliveryFee,
                        Status = TransactionStatus.Completed,
                        PaymentMethod = PaymentMethod.Wallet,
                        Note = $"رد رسوم التوصيل غير المستخدمة للطلب {order.OrderNo}",
                        CreatedAt = now
                    });
                }

                // عمولة المنصة لحساب المنصة المكوّن
                if (order.PlatformCommission > 0)
                {
                    var commissionUser = _userRepo.GetByEmail(_platformSettings.CommissionWalletEmail)
                        ?? throw new InvalidOperationException($"حساب عمولة المنصة بالبريد {_platformSettings.CommissionWalletEmail} غير موجود.");
                    var commissionWallet = _walletRepo.GetByUserId(commissionUser.Id)
                        ?? throw new InvalidOperationException("محفظة حساب عمولة المنصة غير موجودة.");
                    commissionWallet.AvailableBalance += order.PlatformCommission;
                    _transactionRepo.Add(new WalletTransaction
                    {
                        WalletId = commissionWallet.WalletId,
                        OrderId = order.OrderId,
                        Type = TransactionType.EscrowRelease,
                        Amount = order.PlatformCommission,
                        Status = TransactionStatus.Completed,
                        PaymentMethod = PaymentMethod.Wallet,
                        Note = $"عمولة المنصة (2%) من الطلب {order.OrderNo}",
                        CreatedAt = now
                    });
                }

                order.Status = OrderStatus.Completed;
                order.CompletedAt = now;
                order.Lot.Status = LotStatus.Sold;
                if (order.Delivery != null)
                {
                    order.Delivery.Status = DeliveryStatus.Delivered;
                    order.Delivery.ConfirmedAt = now;
                }
                dispute.Status = DisputeStatus.ResolvedRelease;

                _notificationService.Send(
                    order.Lot.FactoryId,
                    "تم الفصل في النزاع لصالحك",
                    $"تم رفض النزاع على الطلب {order.OrderNo} وتحرير {factoryNet:N0} ج.م إلى محفظتك.",
                    "dispute");

                _notificationService.Send(
                    order.WorkshopId,
                    "نتيجة مراجعة النزاع",
                    $"بعد فحص تفاصيل النزاع للطلب {order.OrderNo}، قررت الإدارة تحرير الضمان للمصنع.",
                    "dispute");
            }

            dispute.ResolutionNote = string.IsNullOrWhiteSpace(resolutionNote) ? "تمت المراجعة واتخاذ القرار من الإدارة." : resolutionNote.Trim();
            dispute.ResolvedByAdminId = adminUserId;
            dispute.ResolvedAt = now;

            _disputeRepo.Save();
        }
    }
}