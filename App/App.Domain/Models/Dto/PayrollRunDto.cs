namespace App.Domain.Models.Dto
{
    public sealed class PayrollRunDto
    {
        public int Id { get; set; }
        public int PeriodYear { get; set; }
        public int PeriodMonth { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime? CreatedDate { get; set; }
        public string? CreatedBy { get; set; }
        public int EmployeeCount { get; set; }
        public decimal TotalGrossSalary { get; set; }
        public decimal TotalNetSalary { get; set; }
    }
}

