using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace TadweerHub.PL.ViewModels.Factory
{
    public class CreateLotVM
    {
        [Required(ErrorMessage = "عنوان اللوط مطلوب")]
        [StringLength(150, ErrorMessage = "العنوان لا يتخطى 150 حرف")]
        public string Title { get; set; } = "";

        [Required(ErrorMessage = "اختر نوع الخامة")]
        public int MaterialTypeId { get; set; }

        [Required(ErrorMessage = "الوزن مطلوب")]
        [Range(1, 1000000, ErrorMessage = "الوزن لازم يكون أكبر من 0 كجم")]
        public decimal WeightKg { get; set; }

        [Range(0, 100000, ErrorMessage = "عدد الرولات غير صحيح")]
        public int RollsCount { get; set; }

        [Required(ErrorMessage = "السعر الإجمالي مطلوب")]
        [Range(1, 100000000, ErrorMessage = "السعر لازم يكون أكبر من 0 ج.م")]
        public decimal TotalPrice { get; set; }

        public string? ColorName { get; set; }
        public string ColorHex { get; set; } = "#2F5D3A";
        public string? Condition { get; set; } = "بواقي قص — جديد";
        public string? Governorate { get; set; }
        public string? PickupAddress { get; set; }
        public string? Description { get; set; }

        public List<IFormFile>? Images { get; set; }
    }
}