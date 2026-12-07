using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;
using TadweerHub.BLL.Services.Interfaces;
using TadweerHub.DAL.Entities;
using TadweerHub.DAL.Enums;
using TadweerHub.DAL.Repositories.Classes;
using TadweerHub.DAL.Repositories.Interfaces;

namespace TadweerHub.BLL.Services.Classes
{
    public class DriverService : IDriverService
    {
        private readonly IDriverRepository _driverRepository;
        private readonly IDeliveryRepository _deliveryRepository;
        private readonly IWalletRepository _walletRepository;
        private readonly IWalletTransactionRepository _transactionRepository;
        public DriverService(IDriverRepository driverRepository, IDeliveryRepository deliveryRepository, IWalletRepository walletRepository, IWalletTransactionRepository walletTransactionRepository )
        {
            _driverRepository = driverRepository;
            _deliveryRepository = deliveryRepository;
            _walletRepository = walletRepository;
            _transactionRepository = walletTransactionRepository;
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
            try
            {
                _deliveryRepository.Save();
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new InvalidOperationException("البيانات اتغيرت، حاول تاني.");
            }

        }
        public void ConfirmDelivery(int driverUserId, int orderId, string deliveryCode, decimal? weighedKg)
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

            // الكود غلط: نسجّل المحاولة ونرفض
            if (!string.Equals(delivery.DeliveryCode, deliveryCode?.Trim(), StringComparison.Ordinal))
            {
                delivery.FailedAttempts++;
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

            if (workshopWallet.HeldBalance < order.TotalAmount)
                throw new InvalidOperationException("الرصيد المحجوز في الضمان غير كافٍ لإتمام التسليم.");

            // توزيع المبلغ: سعر اللوط - عمولة المنصة للمصنع، وأجر التوصيل للسائق
            var factoryAmount = order.LotPrice - order.PlatformCommission;
            var driverAmount = order.DeliveryFee;

            workshopWallet.HeldBalance -= order.TotalAmount;
            factoryWallet.AvailableBalance += factoryAmount;
            driverWallet.AvailableBalance += driverAmount;

            var now = DateTime.UtcNow;
            AddRelease(workshopWallet.WalletId, order, -order.TotalAmount, "تحرير الضمان بعد تأكيد التسليم", now);
            AddRelease(factoryWallet.WalletId, order, factoryAmount, "ثمن اللوط بعد خصم عمولة المنصة", now);
            AddRelease(driverWallet.WalletId, order, driverAmount, "أجر التوصيل", now);

            delivery.Status = DeliveryStatus.Delivered;
            delivery.ConfirmedAt = now;
            delivery.WeighedKg = weighedKg;
            order.Status = OrderStatus.Completed;
            order.CompletedAt = now;
            lot.Status = LotStatus.Sold;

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
