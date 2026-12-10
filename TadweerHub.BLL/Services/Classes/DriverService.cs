using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System;
using System.Collections.Generic;
using System.Text;
using TadweerHub.BLL.Services.Interfaces;
using TadweerHub.BLL.Settings;
using TadweerHub.DAL.Entities;
using TadweerHub.DAL.Enums;
using TadweerHub.DAL.Repositories.Classes;
using TadweerHub.DAL.Repositories.Interfaces;

namespace TadweerHub.BLL.Services.Classes
{
    public class DriverService : IDriverService
    {
        private const decimal WeightToleranceRate = 0.05m;
        private const int MaxDeliveryCodeAttempts = 3;
        private static readonly TimeSpan DeliveryCodeLifetime = TimeSpan.FromHours(48);
        private readonly IDriverRepository _driverRepository;
        private readonly IDeliveryRepository _deliveryRepository;
        private readonly IWalletRepository _walletRepository;
        private readonly IWalletTransactionRepository _transactionRepository;
        private readonly IUserRepository _userRepository;
        private readonly INotificationService _notificationService;
        private readonly PlatformSettings _platformSettings;
        public DriverService(IDriverRepository driverRepository, 
            IDeliveryRepository deliveryRepository, 
            IWalletRepository walletRepository, 
            IWalletTransactionRepository walletTransactionRepository ,
            IUserRepository userRepository,
            INotificationService notificationService,
            PlatformSettings platformSettings)
        {
            _driverRepository = driverRepository;
            _deliveryRepository = deliveryRepository;
            _walletRepository = walletRepository;
            _transactionRepository = walletTransactionRepository;
            _userRepository = userRepository;
            _notificationService = notificationService;
            _platformSettings = platformSettings;
        }
        public Driver GetProfile(int driverUserId)
        {
            return _driverRepository.GetByUserId(driverUserId , includeUser : true) ?? throw new InvalidOperationException("حساب السائق غير موجود.");
        }
        public IReadOnlyList<Delivery> GetMyDeliveries(int driverUserId)
        {
            return _deliveryRepository.GetByDriverId(driverUserId);
        }
        public IReadOnlyList<Delivery> GetAvailableDeliveries()
        {
            return _deliveryRepository.GetUnassigned();
        }
        public void AcceptDelivery(int driverUserId, int orderId)
        {
            var driver = GetProfile(driverUserId);
            if (!driver.IsAvailable)
                throw new InvalidOperationException("حسابك غير متاح للتوصيل حاليا");
            var delivery = _deliveryRepository.GetByOrderId(orderId)
               ??throw new InvalidOperationException("التوصيلة دي مش موجودة");
            if (delivery.DriverId != null || delivery.Order.Status != OrderStatus.Paid)
                throw new InvalidOperationException("التوصيلة دي اتقبلت من سائئق تاني أو مبقتش متاحة");
            delivery.DriverId = driverUserId;
            delivery.Status = DeliveryStatus.InTransit;
            delivery.StartedAt = DateTime.UtcNow;
            delivery.Order.Status = OrderStatus.InTransit;

            _notificationService.Send(delivery.Order.WorkshopId, "تم تعيين سائق لطلبك", $"قبل السائق توصيل طلبك رقم {delivery.Order.OrderNo} وهو في الطريق للاستلام.", "delivery");
            _notificationService.Send(delivery.Order.Lot.FactoryId, "سائق في الطريق للاستلام", $"تم تعيين سائق لاستلام اللوط الخاص بالطلب {delivery.Order.OrderNo}.", "delivery");
            try
            {
                _deliveryRepository.Save();
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new InvalidOperationException("البيانات اتغيرت، حاول تاني.");
            }

        }
        public void ConfirmDelivery(int driverUserId, int orderId, string deliveryCode, decimal? weighedKg, string? weighbridgeImageUrl = null)
        {
            var delivery = _deliveryRepository.GetByOrderId(orderId)
                ?? throw new InvalidOperationException("التوصيلة دي مش موجودة.");

            if (delivery.DriverId != driverUserId)
                throw new InvalidOperationException("التوصيلة دي مش بتاعتك.");
            if (delivery.Status == DeliveryStatus.Delivered)
                throw new InvalidOperationException("التوصيلة دي اتسلمت قبل كده.");
            if (weighedKg is <= 0)
                throw new InvalidOperationException("وزن الميزان لازم يكون أكبر من صفر.");

            var order = delivery.Order;

            if (order.Status != OrderStatus.InTransit)
                throw new InvalidOperationException("الطلب ده مش في مرحلة التسليم، مينفعش يتأكد استلامه.");
            if (delivery.Status != DeliveryStatus.InTransit && delivery.Status != DeliveryStatus.HandedOver)
                throw new InvalidOperationException("التوصيلة مش في حالة تسمح بتأكيد التسليم.");
            if (_transactionRepository.HasEscrowSettled(order.OrderId))
                throw new InvalidOperationException("تمت تسوية الضمان للطلب ده قبل كده.");
            if (delivery.FailedAttempts >= MaxDeliveryCodeAttempts)
                throw new InvalidOperationException("كود التسليم مقفول، اطلب من الورشة إصدار كود جديد.");
            if (delivery.AssignedAt.Add(DeliveryCodeLifetime) < DateTime.UtcNow)
                throw new InvalidOperationException("انتهت صلاحية كود التسليم، اطلب كوداً جديداً من الورشة.");

            // الكود غلط: نسجّل المحاولة ونرفض
            if (!string.Equals(delivery.DeliveryCode, deliveryCode?.Trim(), StringComparison.Ordinal))
            {
                delivery.FailedAttempts++;
                if (delivery.FailedAttempts >= MaxDeliveryCodeAttempts)
                {
                    delivery.DeliveryCode = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
                    delivery.FailedAttempts = 0;
                    _notificationService.Send(
                        order.WorkshopId,
                        "تم إصدار كود تسليم جديد",
                        $"تم إصدار كود تسليم جديد للطلب {order.OrderNo} بعد تجاوز عدد المحاولات المسموح.",
                        "delivery");
                }
                _deliveryRepository.Save();
                throw new InvalidOperationException(
                    $"كود التسليم غير صحيح للطلب {order.OrderNo}. اطلب الكود الصحيح من الورشة.");
            }

            var lot = order.Lot;

            var workshopWallet = _walletRepository.GetByUserId(order.WorkshopId)
                ?? throw new InvalidOperationException("محفظة الورشة غير موجودة.");
            var factoryWallet = _walletRepository.GetByUserId(lot.FactoryId)
                ?? throw new InvalidOperationException("محفظة المصنع غير موجودة.");
            var driverWallet = _walletRepository.GetByUserId(driverUserId)
                ?? throw new InvalidOperationException("محفظة السائق غير موجودة.");

            if (order.WeightKg > 0 && weighedKg is decimal actualWeight)
            {
                var variance = (actualWeight - order.WeightKg) / order.WeightKg;
                if (Math.Abs(variance) > WeightToleranceRate)
                    throw new InvalidOperationException("الوزن خارج نسبة السماح 5%، ويجب على الورشة فتح نزاع.");
            }

            // توزيع المبلغ: سعر اللوط - عمولة المنصة للمصنع، وأجر التوصيل للسائق
            var factoryAmount = order.LotPrice - order.PlatformCommission;
            var driverAmount = order.DeliveryFee;

            workshopWallet.HeldBalance -= order.TotalAmount;
            factoryWallet.AvailableBalance += factoryAmount;
            driverWallet.AvailableBalance += driverAmount;

            if (order.PlatformCommission > 0)
            {
                var adminWallet = _walletRepository.GetByUserId(_platformSettings.CommissionWalletUserId)
                    ?? throw new InvalidOperationException("محفظة عمولة المنصة غير موجودة.");
                adminWallet.AvailableBalance += order.PlatformCommission;
                AddRelease(adminWallet.WalletId, order, order.PlatformCommission, $"عمولة المنصة (2%) من الطلب {order.OrderNo}", DateTime.UtcNow);
            }

            var now = DateTime.UtcNow;
            AddRelease(workshopWallet.WalletId, order, -order.TotalAmount, "تحرير الضمان بعد تأكيد التسليم", now);
            AddRelease(factoryWallet.WalletId, order, factoryAmount, "ثمن اللوط بعد خصم عمولة المنصة", now);
            AddRelease(driverWallet.WalletId, order, driverAmount, "أجر التوصيل", now);

            delivery.Status = DeliveryStatus.Delivered;
            delivery.ConfirmedAt = now;
            delivery.WeighedKg = weighedKg;
            if (!string.IsNullOrWhiteSpace(weighbridgeImageUrl))
                delivery.WeighbridgeImageUrl = weighbridgeImageUrl;
            order.Status = OrderStatus.Completed;
            order.CompletedAt = now;
            lot.Status = LotStatus.Sold;

            _notificationService.Send(order.WorkshopId, "تم تسليم الطلب بنجاح", $"تم تأكيد استلام الطلب {order.OrderNo} وإغلاق الضمان.", "delivery");
            _notificationService.Send(order.Lot.FactoryId, "تم تحرير مستحقاتك", $"تم تسليم الطلب {order.OrderNo} وإضافة صافي المبلغ إلى محفظتك.", "wallet");

            try
            {
                // كل ده على نفس الـ DbContext، فبيتحفظ كله أو ولا حاجة
                _deliveryRepository.Save();
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new InvalidOperationException("البيانات اتغيرت أثناء التسليم، حاول تاني.");
            }
        }

        private void AddRelease(int walletId, Order order, decimal amount, string note, DateTime now)
        {
            _transactionRepository.Add(new WalletTransaction
            {
                WalletId = walletId,
                Order = order,
                Type = TransactionType.EscrowRelease,
                Amount = amount,
                Status = TransactionStatus.Completed,
                PaymentMethod = PaymentMethod.Wallet,
                Note = note,
                CreatedAt = now
            });
        }
    }
}
