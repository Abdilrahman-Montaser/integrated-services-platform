using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using TadweerHub.BLL.Services.Interfaces;
using TadweerHub.DAL.Entities;
using TadweerHub.DAL.Enums;
using TadweerHub.DAL.Repositories.Interfaces;

namespace TadweerHub.BLL.Services.Classes
{
    public class FactoryService : IFactoryService
    {
        private readonly IFactoryRepository _factoryRepository;
        private readonly ILotRepository _lotRepository;
        private readonly ILotImageRepository _lotImageRepository;
        private readonly IMaterialTypeRepository _materialTypeRepository;
        private readonly IOrderRepository _orderRepository;

        public FactoryService(
            IFactoryRepository factoryRepository,
            ILotRepository lotRepository,
            ILotImageRepository lotImageRepository,
            IMaterialTypeRepository materialTypeRepository,
            IOrderRepository orderRepository)
        {
            _factoryRepository = factoryRepository;
            _lotRepository = lotRepository;
            _lotImageRepository = lotImageRepository;
            _materialTypeRepository = materialTypeRepository;
            _orderRepository = orderRepository;
        }

        public Factory GetProfile(int factoryUserId)
        {
            return _factoryRepository.GetByUserId(factoryUserId, includeUser: true)
                ?? throw new InvalidOperationException("بيانات المصنع غير موجودة.");
        }

        public IReadOnlyList<MaterialType> GetAllMaterialTypes()
        {
            return _materialTypeRepository.GetAll();
        }

        public IReadOnlyList<Lot> GetMyLots(int factoryUserId)
        {
            return _lotRepository.GetByFactoryId(factoryUserId);
        }

        public IReadOnlyList<Order> GetMyOrders(int factoryUserId)
        {
            return _orderRepository.GetByFactoryId(factoryUserId);
        }

        public void CreateLot(int factoryUserId, Lot lot, bool publishNow, List<string> imageUrls)
        {
            var factory = GetProfile(factoryUserId);

            if (string.IsNullOrWhiteSpace(lot.Title))
                throw new InvalidOperationException("من فضلك أدخل عنوان اللوط.");
            if (lot.WeightKg <= 0)
                throw new InvalidOperationException("الوزن لازم يكون أكبر من صفر.");
            if (lot.TotalPrice <= 0)
                throw new InvalidOperationException("السعر لازم يكون أكبر من صفر.");

            // توليد كود فريد للوط مثل LOT-4821
            string code;
            do
            {
                code = $"LOT-{RandomNumberGenerator.GetInt32(1000, 10000)}";
            } while (_lotRepository.CodeExists(code));

            lot.LotCode = code;
            lot.FactoryId = factoryUserId;
            lot.Status = publishNow ? LotStatus.Active : LotStatus.Draft;
            lot.CreatedAt = DateTime.UtcNow;
            lot.Condition = string.IsNullOrWhiteSpace(lot.Condition) ? "بواقي قص — جديد" : lot.Condition.Trim();
            lot.ColorName = string.IsNullOrWhiteSpace(lot.ColorName) ? "غير محدد" : lot.ColorName.Trim();
            lot.ColorHex = string.IsNullOrWhiteSpace(lot.ColorHex) ? "#2F5D3A" : lot.ColorHex;
            lot.Governorate = string.IsNullOrWhiteSpace(lot.Governorate)
                ? (factory.Governorate ?? "القاهرة")
                : lot.Governorate.Trim();
            lot.PickupAddress = string.IsNullOrWhiteSpace(lot.PickupAddress)
                ? (factory.Address ?? lot.Governorate)
                : lot.PickupAddress.Trim();

            // لو المصنع مكتبش عنوان استلام مخصص للوط، ناخد عنوان المصنع المسجل
            if (string.IsNullOrWhiteSpace(lot.PickupAddress))
                lot.PickupAddress = factory.Address ?? factory.Governorate ?? "";

            _lotRepository.Add(lot);
            _lotRepository.Save(); // عشان LotId يتولد من الداتابيز

            // حفظ الصور لو المصنع رفع صور
            if (imageUrls.Count > 0)
            {
                for (int i = 0; i < imageUrls.Count; i++)
                {
                    _lotImageRepository.Add(new LotImage
                    {
                        LotId = lot.LotId,
                        ImageUrl = imageUrls[i],
                        IsPrimary = (i == 0), // أول صورة تبقى الأساسية
                        SortOrder = i + 1
                    });
                }
                _lotImageRepository.Save();
            }
        }

        public void PublishLot(int factoryUserId, string lotCode)
        {
            var lot = _lotRepository.GetByCode(lotCode)
                ?? throw new InvalidOperationException("اللوط غير موجود.");

            if (lot.FactoryId != factoryUserId)
                throw new InvalidOperationException("غير مسموح لك بتعديل هذا اللوط.");

            if (lot.Status != LotStatus.Draft)
                throw new InvalidOperationException("اللوط منشور بالفعل.");

            lot.Status = LotStatus.Active;
            _lotRepository.Update(lot);
            _lotRepository.Save();
        }
    }
}
