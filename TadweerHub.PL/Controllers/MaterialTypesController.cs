using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TadweerHub.DAL.Entities;
using TadweerHub.DAL.Repositories.Interfaces;
using TadweerHub.PL.ViewModels.MaterialTypes;

namespace TadweerHub.PL.Controllers
{
    [Authorize(Roles = "Admin")]
    public class MaterialTypesController : Controller
    {
        private readonly IMaterialTypeRepository _materialTypeRepository;

        public MaterialTypesController(IMaterialTypeRepository materialTypeRepository)
        {
            _materialTypeRepository = materialTypeRepository;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? q)
        {
            var materials = await _materialTypeRepository.GetAllOrderedAsync();
            var lotCounts = await _materialTypeRepository.GetLotCountsByMaterialAsync();
            var query = q?.Trim();

            if (!string.IsNullOrWhiteSpace(query))
                materials = materials.Where(m => m.Name.Contains(query, StringComparison.OrdinalIgnoreCase)).ToList();

            var items = materials.Select(m => new MaterialTypeItemVM
            {
                MaterialTypeId = m.MaterialTypeId,
                Name = m.Name,
                Co2PerTon = m.Co2PerTon,
                WaterLPerTon = m.WaterLPerTon,
                LotsCount = lotCounts.GetValueOrDefault(m.MaterialTypeId)
            }).ToList();

            var model = new MaterialTypeDashboardViewModel
            {
                Items = items,
                SearchQuery = q,
                TotalMaterials = items.Count,
                TotalLinkedLots = items.Sum(i => i.LotsCount),
                AvgCo2PerTon = items.Count == 0 ? 0 : items.Average(i => i.Co2PerTon),
                AvgWaterLPerTon = items.Count == 0 ? 0 : items.Average(i => i.WaterLPerTon)
            };

            return View(model);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new MaterialTypeFormViewModel());
        }

        [HttpPost]
        public async Task<IActionResult> Create(MaterialTypeFormViewModel model)
        {
            model.Name = model.Name?.Trim() ?? string.Empty;
            if (await _materialTypeRepository.NameExistsAsync(model.Name))
                ModelState.AddModelError(nameof(model.Name), "اسم الخامة مستخدم بالفعل.");

            if (!ModelState.IsValid)
                return View(model);

            _materialTypeRepository.Add(new MaterialType
            {
                Name = model.Name,
                Co2PerTon = model.Co2PerTon,
                WaterLPerTon = model.WaterLPerTon
            });
            await _materialTypeRepository.SaveAsync();
            TempData["Success"] = "تمت إضافة نوع الخامة بنجاح.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var material = await _materialTypeRepository.GetByIdAsync(id);
            if (material == null) return NotFound();

            return View(new MaterialTypeFormViewModel
            {
                MaterialTypeId = material.MaterialTypeId,
                Name = material.Name,
                Co2PerTon = material.Co2PerTon,
                WaterLPerTon = material.WaterLPerTon
            });
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, MaterialTypeFormViewModel model)
        {
            if (id != model.MaterialTypeId)
                return BadRequest();

            model.Name = model.Name?.Trim() ?? string.Empty;
            if (await _materialTypeRepository.NameExistsAsync(model.Name, id))
                ModelState.AddModelError(nameof(model.Name), "اسم الخامة مستخدم بالفعل.");

            if (!ModelState.IsValid)
                return View(model);

            var material = await _materialTypeRepository.GetByIdAsync(id);
            if (material == null) return NotFound();

            material.Name = model.Name;
            material.Co2PerTon = model.Co2PerTon;
            material.WaterLPerTon = model.WaterLPerTon;
            _materialTypeRepository.Update(material);
            await _materialTypeRepository.SaveAsync();
            TempData["Success"] = "تم تحديث نوع الخامة بنجاح.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            if (await _materialTypeRepository.HasLotsAsync(id))
            {
                TempData["Error"] = "لا يمكن حذف نوع الخامة لأنه مرتبط بلوطات موجودة.";
                return RedirectToAction(nameof(Index));
            }

            var material = await _materialTypeRepository.GetByIdAsync(id);
            if (material == null) return NotFound();

            _materialTypeRepository.Delete(material);
            await _materialTypeRepository.SaveAsync();
            TempData["Success"] = "تم حذف نوع الخامة بنجاح.";
            return RedirectToAction(nameof(Index));
        }
    }
}
