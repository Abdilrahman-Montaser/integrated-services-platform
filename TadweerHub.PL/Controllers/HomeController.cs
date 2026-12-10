using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using TadweerHub.BLL.Services.Interfaces;
using TadweerHub.DAL.Entities;
using TadweerHub.PL.ViewModels;
using TadweerHub.PL.ViewModels.Lots;

namespace TadweerHub.PL.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILotService _lotService;

        public HomeController(ILotService lotService)
        {
            _lotService = lotService;
        }

        public async Task<IActionResult> Index()
        {
            var latestLots = (await _lotService.GetLatestActiveLotsAsync(4))
                .Select(MapToLotCardVM)
                .ToList();

            return View(latestLots);
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        private static LotCardVM MapToLotCardVM(Lot l)
        {
            var images = l.LotImages
                .OrderByDescending(i => i.IsPrimary)
                .ThenBy(i => i.SortOrder)
                .Select(i => i.ImageUrl)
                .Where(url => !string.IsNullOrWhiteSpace(url))
                .ToList();

            return new LotCardVM
            {
                Code = l.LotCode,
                Name = l.Title,
                Material = l.MaterialType?.Name ?? "—",
                Condition = l.Condition ?? "—",
                ColorName = l.ColorName ?? "—",
                ColorHex = l.ColorHex ?? "#C4962C",
                IsLight = (l.ColorHex ?? "").ToUpperInvariant() is "#ECE6D8" or "#C6B186" or "#FFFFFF" or "#F6F1E7",
                WeightKg = l.WeightKg,
                RollsCount = l.RollsCount,
                Price = l.TotalPrice,
                Governorate = l.Governorate ?? "—",
                Factory = l.Factory?.CompanyName ?? "—",
                Status = l.Status.ToString().ToLowerInvariant(),
                ImageUrl = images.FirstOrDefault(),
                Images = images
            };
        }
    }
}