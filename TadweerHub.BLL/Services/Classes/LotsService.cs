using TadweerHub.BLL.Services.Interfaces;
using TadweerHub.DAL.Entities;
using TadweerHub.DAL.Repositories.Interfaces;

namespace TadweerHub.BLL.Services.Classes
{
    public class LotService : ILotService
    {
        private readonly ILotRepository _lotRepository;
        private readonly IMaterialTypeRepository _materialTypeRepository;

        public LotService(
            ILotRepository lotRepository,
            IMaterialTypeRepository materialTypeRepository)
        {
            _lotRepository = lotRepository;
            _materialTypeRepository = materialTypeRepository;
        }

        public IReadOnlyList<Lot> GetLatestActiveLots(int count = 4)
        {
            return _lotRepository.GetActiveLots()
                .Take(count)
                .ToList();
        }

        public async Task<IReadOnlyList<Lot>> GetLatestActiveLotsAsync(int count = 4)
        {
            var lots = await _lotRepository.GetActiveLotsAsync();
            return lots.Take(count).ToList();
        }

        public IReadOnlyList<Lot> SearchActiveLots(
            string? material,
            string? governorate,
            decimal? maxPrice,
            string? query)
        {
            IEnumerable<Lot> lots = _lotRepository.GetActiveLots();

            if (!string.IsNullOrWhiteSpace(material))
                lots = lots.Where(l => string.Equals(l.MaterialType?.Name, material.Trim(), StringComparison.OrdinalIgnoreCase));

            if (!string.IsNullOrWhiteSpace(governorate))
                lots = lots.Where(l => string.Equals(l.Governorate, governorate.Trim(), StringComparison.OrdinalIgnoreCase));

            if (maxPrice.HasValue && maxPrice.Value > 0)
                lots = lots.Where(l => l.TotalPrice <= maxPrice.Value);

            if (!string.IsNullOrWhiteSpace(query))
            {
                var q = query.Trim();
                lots = lots.Where(l =>
                    l.Title.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                    l.LotCode.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                    (l.Factory?.CompanyName?.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false));
            }

            return lots.ToList();
        }

        public async Task<IReadOnlyList<Lot>> SearchActiveLotsAsync(
            string? material,
            string? governorate,
            decimal? maxPrice,
            string? query)
        {
            var lots = await _lotRepository.GetActiveLotsAsync();
            IEnumerable<Lot> filteredLots = lots;

            if (!string.IsNullOrWhiteSpace(material))
                filteredLots = filteredLots.Where(l => string.Equals(l.MaterialType?.Name, material.Trim(), StringComparison.OrdinalIgnoreCase));

            if (!string.IsNullOrWhiteSpace(governorate))
                filteredLots = filteredLots.Where(l => string.Equals(l.Governorate, governorate.Trim(), StringComparison.OrdinalIgnoreCase));

            if (maxPrice.HasValue && maxPrice.Value > 0)
                filteredLots = filteredLots.Where(l => l.TotalPrice <= maxPrice.Value);

            if (!string.IsNullOrWhiteSpace(query))
            {
                var q = query.Trim();
                filteredLots = filteredLots.Where(l =>
                    l.Title.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                    l.LotCode.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                    (l.Factory?.CompanyName?.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false));
            }

            return filteredLots.ToList();
        }

        public async Task<IReadOnlyList<string>> GetAllMaterialNamesAsync()
        {
            var materials = await _materialTypeRepository.GetAllOrderedAsync();
            return materials.Select(m => m.Name).ToList();
        }

        public async Task<Lot?> GetLotDetailsByCodeAsync(string lotCode)
        {
            if (string.IsNullOrWhiteSpace(lotCode)) return null;
            return await _lotRepository.GetDetailsByCodeAsync(lotCode.Trim());
        }

        public Lot? GetLotDetailsByCode(string lotCode)
        {
            if (string.IsNullOrWhiteSpace(lotCode)) return null;
            return _lotRepository.GetDetailsByCode(lotCode.Trim());
        }

        public async Task<IReadOnlyList<string>> GetActiveGovernoratesAsync()
        {
            var lots = await _lotRepository.GetActiveLotsAsync();
            return lots
                .Select(l => l.Governorate)
                .Where(g => !string.IsNullOrWhiteSpace(g))
                .Distinct()
                .OrderBy(g => g)
                .ToList();
        }

        public IReadOnlyList<string> GetAllMaterialNames()
        {
            return _materialTypeRepository.GetAll()
                .Select(m => m.Name)
                .ToList();
        }

        public IReadOnlyList<string> GetActiveGovernorates()
        {
            return _lotRepository.GetActiveLots()
                .Select(l => l.Governorate)
                .Where(g => !string.IsNullOrWhiteSpace(g))
                .Distinct()
                .OrderBy(g => g)
                .ToList();
        }
    }
}