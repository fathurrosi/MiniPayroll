using App.Domain.Interfaces;

namespace App.Domain.Entities
{
    public partial class TblUser : IBranchTenantEntity
    {
        public Guid? CompanyProfileId { get; set; }
        public Guid? BranchId { get; set; }
        public bool IsSuperAdmin { get; set; }
    }

    public partial class TblRole : ITenantEntity
    {
        public Guid? CompanyProfileId { get; set; }
    }

    public partial class TblDepartment : IBranchTenantEntity
    {
        public Guid? CompanyProfileId { get; set; }
        public Guid? BranchId { get; set; }
    }

    public partial class TblPosition : ITenantEntity
    {
        public Guid? CompanyProfileId { get; set; }
    }

    public partial class TblEmployee : IBranchTenantEntity
    {
        public Guid? CompanyProfileId { get; set; }
        public Guid? BranchId { get; set; }
    }

    public partial class TblHoliday : IBranchTenantEntity
    {
        public Guid? CompanyProfileId { get; set; }
        public Guid? BranchId { get; set; }
    }

    public partial class TblShift : IBranchTenantEntity
    {
        public Guid? CompanyProfileId { get; set; }
        public Guid? BranchId { get; set; }
    }

    public partial class TblShiftPattern : IBranchTenantEntity
    {
        public Guid? CompanyProfileId { get; set; }
        public Guid? BranchId { get; set; }
    }

    public partial class TblLeaveType : ITenantEntity
    {
        public Guid? CompanyProfileId { get; set; }
    }

    public partial class TblOvertimeType : ITenantEntity
    {
        public Guid? CompanyProfileId { get; set; }
    }

    public partial class TblOvertimeRate : ITenantEntity
    {
        public Guid? CompanyProfileId { get; set; }
    }

    public partial class TblSalaryComponent : ITenantEntity
    {
        public Guid? CompanyProfileId { get; set; }
    }

    public partial class TblAllowance : ITenantEntity
    {
        public Guid? CompanyProfileId { get; set; }
    }

    public partial class TblDeduction : ITenantEntity
    {
        public Guid? CompanyProfileId { get; set; }
    }

    public partial class TblPayrollPolicy : IBranchTenantEntity
    {
        public Guid? CompanyProfileId { get; set; }
        public Guid? BranchId { get; set; }
    }

    public partial class TblEmployeeShift : IBranchTenantEntity
    {
        public Guid? CompanyProfileId { get; set; }
        public Guid? BranchId { get; set; }
    }

    public partial class TblEmployeeShiftSchedule : IBranchTenantEntity
    {
        public Guid? CompanyProfileId { get; set; }
        public Guid? BranchId { get; set; }
    }

    public partial class TblAttendance : IBranchTenantEntity
    {
        public Guid? CompanyProfileId { get; set; }
        public Guid? BranchId { get; set; }
    }

    public partial class TblLeaveRequest : IBranchTenantEntity
    {
        public Guid? CompanyProfileId { get; set; }
        public Guid? BranchId { get; set; }
    }

    public partial class TblOvertime : IBranchTenantEntity
    {
        public Guid? CompanyProfileId { get; set; }
        public Guid? BranchId { get; set; }
    }

    public partial class TblEmployeeSalary : IBranchTenantEntity
    {
        public Guid? CompanyProfileId { get; set; }
        public Guid? BranchId { get; set; }
    }

    public partial class TblEmployeePayroll : ITenantEntity
    {
        public Guid? CompanyProfileId { get; set; }
    }

    public partial class TblEmployeeAllowance : ITenantEntity
    {
        public Guid? CompanyProfileId { get; set; }
    }

    public partial class TblEmployeeDeduction : ITenantEntity
    {
        public Guid? CompanyProfileId { get; set; }
    }

    public partial class TblPayrollRun : IBranchTenantEntity
    {
        public Guid? CompanyProfileId { get; set; }
        public Guid? BranchId { get; set; }
    }

    public partial class TblPayrollResult : IBranchTenantEntity
    {
        public Guid? CompanyProfileId { get; set; }
        public Guid? BranchId { get; set; }
    }

    public partial class TblPayslip : ITenantEntity
    {
        public Guid? CompanyProfileId { get; set; }
    }
}

