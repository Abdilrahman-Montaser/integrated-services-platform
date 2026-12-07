using System;
using System.Collections.Generic;
using System.Text;
using TadweerHub.DAL.Entities;

namespace TadweerHub.DAL.Repositories.Interfaces
{
    public interface IDeliveryRepository : IGenericRepository<Delivery>
    {
        // توصيلات سائق للعرض فقط
        IReadOnlyList<Delivery> GetByDriverId(int driverId);

        // توصيلات لسه محدش قبلها
        IReadOnlyList<Delivery> GetUnassigned();

        // توصيلة للتعديل
        Delivery? GetByOrderId(int orderId);
    }
}
