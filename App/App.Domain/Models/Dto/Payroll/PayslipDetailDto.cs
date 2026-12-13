namespace App.Domain.Models.Dto.Payroll
{
    public sealed class PayslipComponentItemDto
    {
        public string Name { get; set; } = string.Empty;
        public decimal Amount { get; set; }
    }

    public sealed class PayslipDetailDto
    {
        public int PayrollResultId { get; set; }
        public int PayrollRunId { get; set; }
        public int PeriodYear { get; set; }
        public int PeriodMonth { get; set; }
        public string PeriodLabel { get; set; } = string.Empty;
        public string RunStatus { get; set; } = string.Empty;
        public DateTime? GeneratedDate { get; set; }

        // Company
        public string CompanyName { get; set; } = "Company Name";
        public string CompanyAddress { get; set; } = string.Empty;
        public string? CompanyPhone { get; set; }
        public string? CompanyEmail { get; set; }
        public string? CompanyTaxNumber { get; set; }
        public string? CompanyLogoPath { get; set; }

        // Employee
        public int EmployeeId { get; set; }
        public string EmployeeCode { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string? Gender { get; set; }
        public string? Department { get; set; }
        public string? Position { get; set; }
        public string? Ptkpcode { get; set; }
        public string? Npwp { get; set; }
        public string? BankName { get; set; }
        public string? BankAccountNumber { get; set; }

        // Earnings
        public decimal BasicSalary { get; set; }
        public decimal Allowance { get; set; }
        public decimal Overtime { get; set; }
        public decimal GrossSalary { get; set; }
        public List<PayslipComponentItemDto> AllowanceItems { get; set; } = new();

        // Deductions
        public decimal Bpjskesehatan { get; set; }
        public decimal Bpjsketenagakerjaan { get; set; }
        public decimal BiayaJabatan { get; set; }
        public decimal Pph21 { get; set; }
        public decimal AttendanceDeduction { get; set; }
        public decimal TotalDeduction { get; set; }
        public decimal NetSalary { get; set; }
    }
}

