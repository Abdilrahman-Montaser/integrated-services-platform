using Microsoft.AspNetCore.Mvc;
using TadweerHub.PL.Mock;
using TadweerHub.PL.ViewModels.Orders;
using TadweerHub.PL.ViewModels.Wallets;
using TadweerHub.PL.ViewModels.Lots;
using TadweerHub.BLL.Services.Interfaces;

namespace TadweerHub.PL.Controllers
{
    public class WorkShopController : Controller
    {
        private readonly IWorkShopServices _workShopServices;
        public WorkShopController(IWorkShopServices workShopServices)
        {
            _workShopServices = workShopServices;
        }
        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Buy(string code, string deliveryAddress)
        {
            int currentWorkshopId = 1;

            var isSuccess = _workShopServices.BuyLot(code, currentWorkshopId, deliveryAddress, out string message);

            if (!isSuccess)
            {
                TempData["Error"] = message;
                return RedirectToAction("Details", "Lots", new { id = code });
            }

            TempData["Success"] = message;
            return RedirectToAction(nameof(Index));
        }
    }
}
    
