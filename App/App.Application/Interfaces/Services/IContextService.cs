namespace App.Application.Interfaces.Services
{
    public interface IContextService
    {
        string? Username { get; }
        bool IsAuthenticated { get; }
        string? IpAddress { get; }
        string? UserAgent { get; }
        string? Email { get; }

        bool IsSuperAdmin { get; }
        Guid? CompanyProfileId { get; }
        Guid? BranchId { get; }
        Guid? ActiveCompanyProfileId { get; }
    }
}
