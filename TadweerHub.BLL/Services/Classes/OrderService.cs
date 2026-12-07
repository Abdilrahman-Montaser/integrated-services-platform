using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using TadweerHub.BLL.Services.Interfaces;
using TadweerHub.DAL.Entities;
using TadweerHub.DAL.Enums;
using TadweerHub.DAL.Repositories.Interfaces;

namespace TadweerHub.BLL.Services.Classes
{
    public class OrderService : IOrderService
    {
        private const decimal CommissionRate = 0.02m;   // بتتخصم من المصنع
        private const decimal DefaultDistanceKm = 50m;  // تقدير مؤقت

        private readonly IOrderRepository _orderRepository;
        private readonly ILotRepository _lotRepository;
        private readonly IWalletRepository _walletRepository;
        private readonly IWalletTransactionRepository _transactionRepository;

        public OrderService(
            IOrderRepository orderRepository,
            ILotRepository lotRepository,
            IWalletRepository walletRepository,
            IWalletTransactionRepository transactionRepository)
        {
            _orderRepository = orderRepository;
            _lotRepository = lotRepository;
            _walletRepository = walletRepository;
            _transactionRepository = transactionRepository;
        }

        public IReadOnlyList<Order> GetWorkshopOrders(int workshopId)
        {
            return _orderRepository.GetByWorkshopId(workshopId);
        }

        public Order? GetWorkshopOrderDetails(int orderId, int workshopId)
        {
            return _orderRepository.GetDetailsForWorkshop(orderId, workshopId);
        }

        public void PlaceOrder(int workshopId, string lotCode, string deliveryAddress)
        {
            if (string.IsNullOrWhiteSpace(deliveryAddress) || deliveryAddress.Trim().Length > 500)
                throw new InvalidOperationException("من فضلك اكتب عنوان استلام صحيح.");

            var lot = _lotRepository.GetByCode(lotCode)
                ?? throw new InvalidOperationException("اللوط ده مش موجود في الداتابيز.");

            if (lot.Status != LotStatus.Active)
                throw new InvalidOperationException("اللوط ده محجوز أو مباع بالفعل.");

            var deliveryFee = 100m + 5m * DefaultDistanceKm;
            var total = lot.TotalPrice + deliveryFee;

            var wallet = _walletRepository.GetByUserId(workshopId);
            if (wallet == null || wallet.AvailableBalance < total)
                throw new InvalidOperationException("رصيدك المتاح غير كافٍ. اشحن محفظتك أولاً.");

            // حجز المبلغ في الضمان وحجز اللوط
            wallet.AvailableBalance -= total;
            wallet.HeldBalance += total;
            lot.Status = LotStatus.Reserved;

            var order = new Order
            {
                OrderNo = $"ORD-{DateTime.UtcNow:yyMMdd}-{Guid.NewGuid().ToString("N")[..8].ToUpper()}",
                LotId = lot.LotId,
                WorkshopId = workshopId,
                WeightKg = lot.WeightKg,
                LotPrice = lot.TotalPrice,
                PlatformCommission = Math.Round(lot.TotalPrice * CommissionRate, 2),
                DeliveryFee = deliveryFee,
                DistanceKm = DefaultDistanceKm,
                TotalAmount = total,
                DeliveryAddress = deliveryAddress.Trim(),
                Status = OrderStatus.Paid,
                CreatedAt = DateTime.UtcNow,
                Delivery = new Delivery
                {
                    Status = DeliveryStatus.Assigned,
                    DeliveryCode = RandomNumberGenerator.GetInt32(100000, 1000000).ToString(),
                    AssignedAt = DateTime.UtcNow
                }
            };
            _orderRepository.Add(order);

            _transactionRepository.Add(new WalletTransaction
            {
                WalletId = wallet.WalletId,
                Order = order,
                Type = TransactionType.EscrowHold,
                Amount = -total,
                Status = TransactionStatus.Completed,
                PaymentMethod = PaymentMethod.Wallet,
                CreatedAt = DateTime.UtcNow
            });

            try
            {
                // كل الريبوز على نفس الـ DbContext، فالحفظ ده بيتم كله أو ولا حاجة
                _orderRepository.Save();
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new InvalidOperationException("البيانات اتغيرت أثناء الشراء، حاول تاني.");
            }
        }
    }
}