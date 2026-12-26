using App.Domain.Entities;
using App.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace App.Infrastructure.Data;

public partial class AppDBContext
{
    private bool IsAuthenticatedUser => _contextService?.IsAuthenticated ?? false;
    private bool IsSuperAdminUser => _contextService?.IsSuperAdmin ?? false;
    private Guid? ActiveCompanyId => _contextService?.ActiveCompanyProfileId;

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TblCompanyProfile>().HasQueryFilter(e =>
            !IsAuthenticatedUser || (IsSuperAdminUser && ActiveCompanyId == null) || e.CompanyProfileId == ActiveCompanyId);

        modelBuilder.Entity<TblBranch>().HasQueryFilter(e =>
            !IsAuthenticatedUser || (IsSuperAdminUser && ActiveCompanyId == null) || e.CompanyProfileId == ActiveCompanyId);

        modelBuilder.Entity<TblUser>().HasQueryFilter(e =>
            !IsAuthenticatedUser || (IsSuperAdminUser && ActiveCompanyId == null) || (!e.IsSuperAdmin && e.CompanyProfileId == ActiveCompanyId));

        modelBuilder.Entity<TblHoliday>().HasQueryFilter(e =>
            !IsAuthenticatedUser || (IsSuperAdminUser && ActiveCompanyId == null) || e.CompanyProfileId == null || e.CompanyProfileId == ActiveCompanyId);

        modelBuilder.Entity<TblRole>().HasQueryFilter(e =>
            !IsAuthenticatedUser || (IsSuperAdminUser && ActiveCompanyId == null) || e.CompanyProfileId == null || e.CompanyProfileId == ActiveCompanyId);

        var strictTenantTypes = new[]
        {
            typeof(TblDepartment),
            typeof(TblPosition),
            typeof(TblEmployee),
            typeof(TblShift),
            typeof(TblShiftPattern),
            typeof(TblLeaveType),
            typeof(TblOvertimeType),
            typeof(TblOvertimeRate),
            typeof(TblSalaryComponent),
            typeof(TblAllowance),
            typeof(TblDeduction),
            typeof(TblPayrollPolicy),
            typeof(TblEmployeeShift),
            typeof(TblEmployeeShiftSchedule),
            typeof(TblAttendance),
            typeof(TblLeaveRequest),
            typeof(TblOvertime),
            typeof(TblEmployeeSalary),
            typeof(TblEmployeePayroll),
            typeof(TblEmployeeAllowance),
            typeof(TblEmployeeDeduction),
            typeof(TblPayrollRun),
            typeof(TblPayrollResult),
            typeof(TblPayslip)
        };

        var dbContextParam = Expression.Constant(this);
        var isAuthProp = Expression.Property(dbContextParam, nameof(IsAuthenticatedUser));
        var isSuperProp = Expression.Property(dbContextParam, nameof(IsSuperAdminUser));
        var activeCompanyProp = Expression.Property(dbContextParam, nameof(ActiveCompanyId));
        var nullGuidConst = Expression.Constant(null, typeof(Guid?));

        foreach (var clrType in strictTenantTypes)
        {
            var entityParam = Expression.Parameter(clrType, "e");
            var companyProp = Expression.Property(entityParam, nameof(ITenantEntity.CompanyProfileId));

            // !IsAuthenticatedUser || (IsSuperAdminUser && ActiveCompanyId == null) || e.CompanyProfileId == ActiveCompanyId
            var notAuth = Expression.Not(isAuthProp);
            var superAll = Expression.AndAlso(isSuperProp, Expression.Equal(activeCompanyProp, nullGuidConst));
            var sameCompany = Expression.Equal(companyProp, activeCompanyProp);

            var body = Expression.OrElse(notAuth, Expression.OrElse(superAll, sameCompany));
            var lambda = Expression.Lambda(body, entityParam);

            modelBuilder.Entity(clrType).HasQueryFilter(lambda);
        }
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        StampTenantProperties();
        return base.SaveChangesAsync(cancellationToken);
    }

    public override int SaveChanges()
    {
        StampTenantProperties();
        return base.SaveChanges();
    }

    private void StampTenantProperties()
    {
        if (!IsAuthenticatedUser)
            return;

        var activeCompanyId = ActiveCompanyId;
        var branchId = _contextService?.BranchId;

        foreach (var entry in ChangeTracker.Entries())
        {
            if (entry.State != EntityState.Added && entry.State != EntityState.Modified)
                continue;

            if (entry.Entity is ITenantEntity tenantEntity)
            {
                if (!IsSuperAdminUser && activeCompanyId.HasValue)
                {
                    tenantEntity.CompanyProfileId = activeCompanyId.Value;
                }
                else if (entry.State == EntityState.Added && !tenantEntity.CompanyProfileId.HasValue && activeCompanyId.HasValue)
                {
                    tenantEntity.CompanyProfileId = activeCompanyId.Value;
                }
            }

            if (entry.Entity is IBranchTenantEntity branchEntity)
            {
                if (!IsSuperAdminUser && branchId.HasValue && !branchEntity.BranchId.HasValue)
                {
                    branchEntity.BranchId = branchId.Value;
                }
            }
        }
    }
}

