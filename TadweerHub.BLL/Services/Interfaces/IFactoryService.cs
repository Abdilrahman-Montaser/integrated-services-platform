using System;
using System.Collections.Generic;
using System.Text;
using TadweerHub.DAL.Entities;

namespace TadweerHub.BLL.Services.Interfaces
{
    public interface IFactoryService
    {
        Factory GetProfile(int factoryUserId);
        IReadOnlyList<MaterialType> GetAllMaterialTypes();
        IReadOnlyList<Lot> GetMyLots(int factoryUserId);
        IReadOnlyList<Order> GetMyOrders(int factoryUserId);
        void CreateLot(int factoryUserId, Lot lot, bool publishNow, List<string> imageUrls);
        void PublishLot(int factoryUserId, string lotCode);
    }
}
