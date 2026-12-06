using App.Application.Interfaces.Repositories;
using App.Application.Interfaces.Services.Payroll;
using App.Domain.Entities;
using App.Domain.Models.Dto.Transactions;
using App.Domain.Models.Request;
using App.Domain.Models.Response;
using App.Infrastructure.Extensions;
using MapsterMapper;
using Microsoft.Extensions.Logging;

namespace App.Infrastructure.Services.Payroll
{
    public class OvertimeRateService : IOvertimeRateService
    {
        private readonly IGenericRepository<TblOvertimeRate> _rateRepo;
        private readonly IMapper _mapper;
        private readonly ILogger<OvertimeRateService> _logger;

        public OvertimeRateService(
            IGenericRepository<TblOvertimeRate> rateRepo,
            IMapper mapper,
            ILogger<OvertimeRateService> logger)
        {
            _rateRepo = rateRepo;
            _mapper = mapper;
            _logger = logger;
        }

        public async Task<PagedResponse<OvertimeRateDto>> GetPagedAsync(DataTableRequest model)
        {
            try
            {
                var entityResult = await _rateRepo.GetPagedAsync(model);
                return entityResult.MapPaged<TblOvertimeRate, OvertimeRateDto>(_mapper, model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting paged OvertimeRate");
                throw;
            }
        }

        public async Task<List<OvertimeRateDto>> GetListAsync()
        {
            try
            {
                var list = await _rateRepo.GetListAsync();
                return _mapper.Map<List<OvertimeRateDto>>(list);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting OvertimeRate list");
                throw;
            }
        }

        public async Task<OvertimeRateDto?> GetByIdAsync(int id)
        {
            try
            {
                var entity = await _rateRepo.FindAsync(t => t.Id == id);
                return entity == null ? null : _mapper.Map<OvertimeRateDto>(entity);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting OvertimeRate by ID {Id}", id);
                throw;
            }
        }

        public async Task<OvertimeRateDto> SaveAsync(OvertimeRateDto model)
        {
            try
            {
                if (model.HourFrom == null || model.HourFrom <= 0)
                    throw new ArgumentException("Hour From must be greater than 0.");

                if (model.HourTo.HasValue && model.HourTo.Value < model.HourFrom.Value)
                    throw new ArgumentException("Hour To cannot be less than Hour From.");

                if (model.Multiplier == null || model.Multiplier <= 0)
                    throw new ArgumentException("Multiplier must be greater than 0.");

                if (model.Id == 0)
                {
                    var entity = new TblOvertimeRate
                    {
                        DayCategory = model.DayCategory,
                        HourFrom = model.HourFrom,
                        HourTo = model.HourTo,
                        Multiplier = model.Multiplier,
                        EffectiveDate = model.EffectiveDate,
                        IsActive = model.IsActive ?? true,
                        Description = model.Description?.Trim()
                    };
                    var added = await _rateRepo.AddAsync(entity);
                    return _mapper.Map<OvertimeRateDto>(added);
                }
                else
                {
                    var existing = await _rateRepo.FindAsync(t => t.Id == model.Id)
                        ?? throw new KeyNotFoundException($"Overtime Rate ID {model.Id} not found.");

                    existing.DayCategory = model.DayCategory;
                    existing.HourFrom = model.HourFrom;
                    existing.HourTo = model.HourTo;
                    existing.Multiplier = model.Multiplier;
                    existing.EffectiveDate = model.EffectiveDate;
                    existing.IsActive = model.IsActive ?? true;
                    existing.Description = model.Description?.Trim();

                    var updated = await _rateRepo.UpdateAsync(existing);
                    return _mapper.Map<OvertimeRateDto>(updated);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving OvertimeRate");
                throw;
            }
        }

        public async Task<int> DeleteAsync(int id)
        {
            try
            {
                var entity = await _rateRepo.FindAsync(t => t.Id == id)
                    ?? throw new KeyNotFoundException($"Overtime Rate ID {id} not found.");
                return await _rateRepo.Remove(entity);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting OvertimeRate ID {Id}", id);
                throw;
            }
        }
    }
}

