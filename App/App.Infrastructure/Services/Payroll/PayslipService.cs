using App.Application.Interfaces.Repositories;
using App.Application.Interfaces.Services;
using App.Application.Interfaces.Services.Masters;
using App.Domain.Entities;
using App.Domain.Models.Dto.Payroll;
using App.Domain.Models.Request;
using App.Domain.Models.Response;
using App.Infrastructure.Extensions;

namespace App.Infrastructure.Services.Payroll
{
    public class PayslipService : IPayslipService
    {
        private readonly IGenericRepository<TblCompanyProfile> _companyProfileRepo;
        private readonly IContextService _context;

        public PayslipService(
            IGenericRepository<TblCompanyProfile> companyProfileRepo,
            IContextService context)
        {
            _companyProfileRepo = companyProfileRepo;
            _context = context;
        }

        public async Task<List<PayslipDto>> GetListAsync()
        {
            var items = await _companyProfileRepo.GetListAsync();
            return items.Select(MapToDto).ToList();
        }

        public async Task<PayslipDto?> GetByIdAsync(Guid id)
        {
            var entity = await _companyProfileRepo.FindAsync(x => x.CompanyProfileId == id);
            return entity == null ? null : MapToDto(entity);
        }

        public async Task<int> DeleteAsync(Guid id)
        {
            var entity = await _companyProfileRepo.FindAsync(x => x.CompanyProfileId == id);
            if (entity == null)
                return 0;

            return await _companyProfileRepo.Remove(entity);
        }

        public async Task<PagedResponse<PayslipDto>> GetPagedAsync(DataTableRequest model)
        {
            var paged = await _companyProfileRepo.GetPagedAsync(model);
            return new PagedResponse<PayslipDto>
            {
                Items = paged.Items.Select(MapToDto).ToList(),
                TotalCount = paged.TotalCount,
                TotalFilteredCount = paged.TotalFilteredCount
            };
        }

        public async Task<PayslipDto> SaveAsync(PayslipDto model)
        {
            var existing = model.CompanyPayslipId == Guid.Empty
                ? null
                : await _companyProfileRepo.FindAsync(x => x.CompanyProfileId == model.CompanyPayslipId);
            if (existing == null)
            {
                var entity = new TblCompanyProfile
                {
                    CompanyProfileId = model.CompanyPayslipId == Guid.Empty ? Guid.NewGuid() : model.CompanyPayslipId,
                    CompanyName = model.CompanyName,
                    CompanyAddress = model.CompanyAddress,
                    LogoFileName = model.LogoFileName,
                    LogoFilePath = model.LogoFilePath,
                    PhoneNumber = model.PhoneNumber,
                    Email = model.Email,
                    Website = model.Website,
                    TaxNumber = model.TaxNumber,
                    IsActive = model.IsActive,
                    CreatedBy = _context.Username,
                    CreatedDate = DateTime.Now
                };
                await _companyProfileRepo.AddAsync(entity);
                model.CompanyPayslipId = entity.CompanyProfileId;
            }
            else
            {
                existing.CompanyName = model.CompanyName;
                existing.CompanyAddress = model.CompanyAddress;
                existing.LogoFileName = model.LogoFileName;
                existing.LogoFilePath = model.LogoFilePath;
                existing.PhoneNumber = model.PhoneNumber;
                existing.Email = model.Email;
                existing.Website = model.Website;
                existing.TaxNumber = model.TaxNumber;
                existing.IsActive = model.IsActive;
                existing.UpdatedBy = _context.Username;
                existing.UpdatedDate = DateTime.Now;
                await _companyProfileRepo.UpdateAsync(existing);
            }

            return model;
        }

        private static PayslipDto MapToDto(TblCompanyProfile x) => new()
        {
            CompanyPayslipId = x.CompanyProfileId,
            CompanyName = x.CompanyName ?? string.Empty,
            CompanyAddress = x.CompanyAddress ?? string.Empty,
            LogoFileName = x.LogoFileName,
            LogoFilePath = x.LogoFilePath,
            PhoneNumber = x.PhoneNumber,
            Email = x.Email,
            Website = x.Website,
            TaxNumber = x.TaxNumber,
            IsActive = x.IsActive
        };
    }
}

