using System;
using System.Collections.Generic;
using System.Text;
using TadweerHub.DAL.Entities;

namespace TadweerHub.BLL.Services.Interfaces
{
    public  interface IDriverService
    {
        public Driver GetProfile(int driverUserId);
        public IReadOnlyList<Delivery> GetMyDeliveries(int driverUserId);
        public IReadOnlyList<Delivery> GetAvailableDeliveries();
        public void AcceptDelivery(int driverUserId, int orderId);

        public void ConfirmDelivery(int driverUserId, int orderId, string deliveryCode, decimal? weighedKg, string? weighbridgeImageUrl = null);
    }
}
