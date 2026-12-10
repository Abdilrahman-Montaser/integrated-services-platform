using System.ComponentModel.DataAnnotations;

namespace TadweerHub.PL.ViewModels.MaterialTypes
{
    public class MaterialTypeFormViewModel
    {
        public int MaterialTypeId { get; set; }

        [Display(Name = "اسم الخامة")]
        [Required(ErrorMessage = "اسم الخامة مطلوب.")]
        [StringLength(100, ErrorMessage = "اسم الخامة يجب ألا يتجاوز 100 حرف.")]
        public string Name { get; set; } = string.Empty;

        [Display(Name = "انبعاثات ثاني أكسيد الكربون لكل طن")]
        [Required(ErrorMessage = "قيمة انبعاثات ثاني أكسيد الكربون مطلوبة.")]
        [Range(0, 1000, ErrorMessage = "القيمة يجب أن تكون بين 0 و1000.")]
        public decimal Co2PerTon { get; set; }

        [Display(Name = "لترات المياه لكل طن")]
        [Required(ErrorMessage = "قيمة استهلاك المياه مطلوبة.")]
        [Range(0, 1000000, ErrorMessage = "القيمة يجب أن تكون بين 0 و1,000,000.")]
        public decimal WaterLPerTon { get; set; }
    }
}
