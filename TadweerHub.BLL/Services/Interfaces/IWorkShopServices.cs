using System;
using System.Collections.Generic;
using System.Text;

namespace TadweerHub.BLL.Services.Interfaces
{
    public interface IWorkShopServices
    {
        bool BuyLot(string lotCode, int workshopId, string deliveryAddress, out string message);
    }
}
