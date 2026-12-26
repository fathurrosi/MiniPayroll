namespace App.Domain.Interfaces
{
    public interface ITenantEntity
    {
        Guid? CompanyProfileId { get; set; }
    }

    public interface IBranchTenantEntity : ITenantEntity
    {
        Guid? BranchId { get; set; }
    }
}

