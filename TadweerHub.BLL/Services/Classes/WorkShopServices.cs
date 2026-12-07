using System;
using System.Collections.Generic;
using System.Text;
using TadweerHub.BLL.Services.Interfaces;
using TadweerHub.DAL.Entities;
using TadweerHub.DAL.Enums;
using TadweerHub.DAL.Repositories.Interfaces;

namespace TadweerHub.BLL.Services.Classes
{
    public class WorkShopServices : IWorkShopServices
    {
        private readonly IGenericRepository<Lot> _lotRepository;
        private readonly IGenericRepository<Order> _orderRepository;
        private readonly IWorkshopRepository _workshopRepository;

        public WorkShopServices(
            IGenericRepository<Lot> lotRepository,
            IGenericRepository<Order> orderRepository,
            IWorkshopRepository workshopRepository)
        {
            _lotRepository = lotRepository;
            _orderRepository = orderRepository;
            _workshopRepository = workshopRepository;
        }

        public bool BuyLot(string lotCode, int workshopId, string deliveryAddress, out string message)
        {
            var lot = _lotRepository.GetAll()
                .FirstOrDefault(l => l.LotCode == lotCode && !l.IsDeleted);

            if (lot == null)
            {
                message = "اللوت غير موجود.";
                return false;
            }

            if (lot.Status != LotStatus.Active)
            {
                message = "هذا اللوت غير متاح للشراء حالياً.";
                return false;
            }

            var workshop = _workshopRepository.GetById(workshopId);
            if (workshop == null)
            {
                message = "بيانات الورشة غير صحيحة.";
                return false;
            }

            const decimal distanceKm = 50m;
            const decimal deliveryFee = 350m;
            var commission = Math.Round(lot.TotalPrice * 0.02m, 2);
            var totalAmount = lot.TotalPrice + deliveryFee;

            lot.Status = LotStatus.Reserved;
            _lotRepository.Update(lot);

            var order = new Order
            {
                OrderNo = $"ORD-{Random.Shared.Next(1050, 1999)}",
                LotId = lot.LotId,
                WorkshopId = workshopId,
                WeightKg = lot.WeightKg,
                LotPrice = lot.TotalPrice,
                PlatformCommission = commission,
                DeliveryFee = deliveryFee,
                DistanceKm = distanceKm,
                TotalAmount = totalAmount,
                DeliveryAddress = deliveryAddress,
                Status = OrderStatus.Paid,
                CreatedAt = DateTime.Now
            };

            _orderRepository.Add(order);
            _orderRepository.Save();

            message = $"تم إتمام طلب الشراء بنجاح برقم {order.OrderNo}.";
            return true;
        }
    }
}

