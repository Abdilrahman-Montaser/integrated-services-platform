namespace TadweerHub.PL.ViewModels.MaterialTypes
{
    public class MaterialTypeDashboardViewModel
    {
        public List<MaterialTypeItemVM> Items { get; set; } = new();
        public string? SearchQuery { get; set; }
        public int TotalMaterials { get; set; }
        public int TotalLinkedLots { get; set; }
        public decimal AvgCo2PerTon { get; set; }
        public decimal AvgWaterLPerTon { get; set; }
    }

    public class MaterialTypeItemVM
    {
        public int MaterialTypeId { get; set; }
        public string Name { get; set; } = string.Empty;
        public decimal Co2PerTon { get; set; }
        public decimal WaterLPerTon { get; set; }
        public int LotsCount { get; set; }
    }
}
