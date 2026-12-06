using System.ComponentModel.DataAnnotations;
using App.Domain.Entities;

namespace App.Domain.Models.Dto.Transactions
{
    public class OvertimeRateDto : BaseDto<TblOvertimeRate>
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Day Category is required.")]
        [Display(Name = "Day Category")]
        public string DayCategory { get; set; } = "WorkingDay";

        [Required(ErrorMessage = "Hour From is required.")]
        [Range(1, 24, ErrorMessage = "Hour From must be between 1 and 24.")]
        [Display(Name = "Hour From")]
        public int? HourFrom { get; set; }

        [Range(1, 24, ErrorMessage = "Hour To must be between 1 and 24.")]
        [Display(Name = "Hour To")]
        public int? HourTo { get; set; }

        [Required(ErrorMessage = "Multiplier is required.")]
        [Range(0.1, 20, ErrorMessage = "Multiplier must be greater than 0.")]
        [Display(Name = "Multiplier")]
        public decimal? Multiplier { get; set; }

        [Display(Name = "Effective Date")]
        public DateOnly? EffectiveDate { get; set; }

        [Display(Name = "Is Active")]
        public bool? IsActive { get; set; }

        [Display(Name = "Description")]
        public string? Description { get; set; }
    }
}
