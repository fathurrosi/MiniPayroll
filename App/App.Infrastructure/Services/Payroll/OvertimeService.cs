using App.Application.Interfaces.Repositories;
using App.Application.Interfaces.Services;
using App.Application.Interfaces.Services.Payroll;
using App.Domain.Entities;
using App.Domain.Enums;
using App.Domain.Models.Dto.Transactions;
using App.Domain.Models.Request;
using App.Domain.Models.Response;
using App.Infrastructure.Extensions;
using MapsterMapper;
using Microsoft.Extensions.Logging;

namespace App.Infrastructure.Services.Payroll
{
    public class OvertimeService : IOvertimeService
    {
        private const decimal MaxWorkingDayOvertimeHoursPerDay = 4m;
        private const decimal MaxWorkingDayOvertimeHoursPerWeek = 18m;

        private readonly IGenericRepository<TblOvertime> _overtimeRepo;
        private readonly IGenericRepository<TblOvertimeCalculation> _calculationRepo;
        private readonly IGenericRepository<TblOvertimeRate> _rateRepo;
        private readonly IGenericRepository<TblOvertimeType> _overtimeTypeRepo;
        private readonly IGenericRepository<TblEmployee> _employeeRepo;
        private readonly IGenericRepository<TblHoliday> _holidayRepo;
        private readonly IGenericRepository<TblLeaveRequest> _leaveRepo;
        private readonly IGenericRepository<TblAttendance> _attendanceRepo;
        private readonly IContextService _context;
        private readonly IMapper _mapper;
        private readonly ILogger<OvertimeService> _logger;

        public OvertimeService(
            IGenericRepository<TblOvertime> overtimeRepo,
            IGenericRepository<TblOvertimeCalculation> calculationRepo,
            IGenericRepository<TblOvertimeRate> rateRepo,
            IGenericRepository<TblOvertimeType> overtimeTypeRepo,
            IGenericRepository<TblEmployee> employeeRepo,
            IGenericRepository<TblHoliday> holidayRepo,
            IGenericRepository<TblLeaveRequest> leaveRepo,
            IGenericRepository<TblAttendance> attendanceRepo,
            IContextService context,
            IMapper mapper,
            ILogger<OvertimeService> logger)
        {
            _overtimeRepo = overtimeRepo;
            _calculationRepo = calculationRepo;
            _rateRepo = rateRepo;
            _overtimeTypeRepo = overtimeTypeRepo;
            _employeeRepo = employeeRepo;
            _holidayRepo = holidayRepo;
            _leaveRepo = leaveRepo;
            _attendanceRepo = attendanceRepo;
            _context = context;
            _mapper = mapper;
            _logger = logger;
        }

        public async Task<PagedResponse<OvertimeDto>> GetPagedAsync(DataTableRequest model)
        {
            try
            {
                var entityResult = await _overtimeRepo.GetPagedAsync(model);
                var paged = entityResult.MapPaged<TblOvertime, OvertimeDto>(_mapper, model);
                await EnrichDtosAsync(paged.Items);
                return paged;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting paged Overtime");
                throw;
            }
        }

        public async Task<PagedResponse<OvertimeDto>> GetPagedApprovalAsync(DataTableRequest model, string? statusFilter = null)
        {
            try
            {
                var filter = (statusFilter ?? "pending").Trim().ToLowerInvariant();
                var entityResult = filter switch
                {
                    "approved" => await _overtimeRepo.GetPagedAsync(t => t.Status == nameof(OvertimeStatus.APPROVED), model),
                    "rejected" => await _overtimeRepo.GetPagedAsync(t => t.Status == nameof(OvertimeStatus.REJECTED), model),
                    "paid" => await _overtimeRepo.GetPagedAsync(t => t.Status == nameof(OvertimeStatus.PAID), model),
                    "all" => await _overtimeRepo.GetPagedAsync(model),
                    _ => await _overtimeRepo.GetPagedAsync(t => t.Status == nameof(OvertimeStatus.SUBMITTED), model)
                };

                var paged = entityResult.MapPaged<TblOvertime, OvertimeDto>(_mapper, model);
                await EnrichDtosAsync(paged.Items);
                return paged;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting paged Overtime Approval");
                throw;
            }
        }

        public async Task<OvertimeDto?> GetByIdAsync(int id)
        {
            try
            {
                var entity = await _overtimeRepo.FindAsync(t => t.Id == id);
                if (entity == null) return null;

                var dto = _mapper.Map<OvertimeDto>(entity);
                await EnrichDtosAsync(new List<OvertimeDto> { dto });
                dto.DayCategory = await ResolveDayCategoryAsync(entity.OvertimeDate, entity.OvertimeCode);
                dto.AttendanceNote = await BuildAttendanceNoteAsync(entity);
                return dto;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting Overtime by ID {Id}", id);
                throw;
            }
        }

        public async Task<OvertimeDto> SaveAsync(OvertimeDto model, bool submitImmediately = false)
        {
            try
            {
                if (model.EmployeeId <= 0)
                    throw new ArgumentException("Employee is required.");

                if (model.EndTime <= model.StartTime)
                    throw new ArgumentException("End Time must be later than Start Time.");

                if (string.IsNullOrWhiteSpace(model.Reason))
                    throw new ArgumentException("Reason is required.");

                decimal totalHours = Math.Round((decimal)(model.EndTime - model.StartTime).TotalHours, 2);
                if (totalHours <= 0)
                    throw new ArgumentException("Total overtime hours must be greater than zero.");

                // 1. Check overlapping overtime on the same date for this employee
                var sameDayList = await _overtimeRepo.GetListAsync(t =>
                    t.EmployeeId == model.EmployeeId &&
                    t.OvertimeDate == model.OvertimeDate &&
                    t.Id != model.Id &&
                    t.Status != nameof(OvertimeStatus.REJECTED));

                bool hasOverlap = sameDayList.Any(existing =>
                    model.StartTime < existing.EndTime && model.EndTime > existing.StartTime);

                if (hasOverlap)
                    throw new InvalidOperationException("Overtime time overlaps with an existing overtime request on the same date.");

                // 2. Check approved leave on the same date
                var approvedLeaves = await _leaveRepo.GetListAsync(l =>
                    l.EmployeeId == model.EmployeeId &&
                    l.ApprovalStatus == true &&
                    l.StartDate <= model.OvertimeDate &&
                    l.EndDate >= model.OvertimeDate);

                if (approvedLeaves.Any())
                    throw new InvalidOperationException("Cannot submit overtime on a date with an approved leave request.");

                // 3. Attendance Cross-Check: block if employee is marked Absent on this date
                var attendance = await _attendanceRepo.FindAsync(a =>
                    a.EmployeeId == model.EmployeeId &&
                    a.AttendanceDate == model.OvertimeDate);

                if (attendance != null && string.Equals(attendance.AttendanceStatus, AttendanceStatus.Absent.ToString(), StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Cannot submit overtime on a date marked as Absent.");

                // 4. Validate daily (4h) & weekly (18h) overtime limits for WorkingDay
                string dayCategory = await ResolveDayCategoryAsync(model.OvertimeDate, model.OvertimeCode);
                if (dayCategory == nameof(OvertimeCategory.WorkingDay))
                {
                    decimal dailyTotal = sameDayList.Sum(x => x.TotalHours) + totalHours;
                    if (dailyTotal > MaxWorkingDayOvertimeHoursPerDay)
                        throw new InvalidOperationException($"Working day overtime cannot exceed {MaxWorkingDayOvertimeHoursPerDay} hours per day (total: {dailyTotal:0.##} hours).");

                    // Monday..Sunday week range containing OvertimeDate
                    int daysFromMonday = ((int)model.OvertimeDate.DayOfWeek + 6) % 7;
                    var weekStart = model.OvertimeDate.AddDays(-daysFromMonday);
                    var weekEnd = weekStart.AddDays(6);

                    var weeklyList = await _overtimeRepo.GetListAsync(t =>
                        t.EmployeeId == model.EmployeeId &&
                        t.OvertimeDate >= weekStart &&
                        t.OvertimeDate <= weekEnd &&
                        t.Id != model.Id &&
                        t.Status != nameof(OvertimeStatus.REJECTED));

                    decimal weeklyTotal = weeklyList.Sum(x => x.TotalHours) + totalHours;
                    if (weeklyTotal > MaxWorkingDayOvertimeHoursPerWeek)
                        throw new InvalidOperationException($"Overtime cannot exceed {MaxWorkingDayOvertimeHoursPerWeek} hours per week (total: {weeklyTotal:0.##} hours).");
                }

                if (model.Id == 0)
                {
                    var entity = new TblOvertime
                    {
                        EmployeeId = model.EmployeeId,
                        OvertimeCode = string.IsNullOrWhiteSpace(model.OvertimeCode) ? null : model.OvertimeCode.Trim(),
                        OvertimeDate = model.OvertimeDate,
                        StartTime = model.StartTime,
                        EndTime = model.EndTime,
                        TotalHours = totalHours,
                        Reason = model.Reason.Trim(),
                        Status = submitImmediately ? nameof(OvertimeStatus.SUBMITTED) : nameof(OvertimeStatus.DRAFT),
                        CreatedDate = DateTime.Now,
                        CreatedBy = _context.Username ?? "System"
                    };

                    var added = await _overtimeRepo.AddAsync(entity);
                    return _mapper.Map<OvertimeDto>(added);
                }
                else
                {
                    var existing = await _overtimeRepo.FindAsync(t => t.Id == model.Id)
                        ?? throw new KeyNotFoundException($"Overtime request ID {model.Id} not found.");

                    if (existing.Status != nameof(OvertimeStatus.DRAFT) &&
                        existing.Status != nameof(OvertimeStatus.SUBMITTED))
                    {
                        throw new InvalidOperationException($"Overtime request with status {existing.Status} cannot be edited.");
                    }

                    existing.EmployeeId = model.EmployeeId;
                    existing.OvertimeCode = string.IsNullOrWhiteSpace(model.OvertimeCode) ? null : model.OvertimeCode.Trim();
                    existing.OvertimeDate = model.OvertimeDate;
                    existing.StartTime = model.StartTime;
                    existing.EndTime = model.EndTime;
                    existing.TotalHours = totalHours;
                    existing.Reason = model.Reason.Trim();
                    if (submitImmediately)
                        existing.Status = nameof(OvertimeStatus.SUBMITTED);
                    existing.UpdatedDate = DateTime.Now;
                    existing.UpdatedBy = _context.Username;

                    var updated = await _overtimeRepo.UpdateAsync(existing);
                    return _mapper.Map<OvertimeDto>(updated);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving Overtime");
                throw;
            }
        }

        public async Task<int> DeleteAsync(int id)
        {
            try
            {
                var entity = await _overtimeRepo.FindAsync(t => t.Id == id)
                    ?? throw new KeyNotFoundException($"Overtime request ID {id} not found.");

                if (entity.Status != nameof(OvertimeStatus.DRAFT) &&
                    entity.Status != nameof(OvertimeStatus.SUBMITTED))
                {
                    throw new InvalidOperationException($"Overtime request with status {entity.Status} cannot be deleted.");
                }

                return await _overtimeRepo.Remove(entity);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting Overtime ID {Id}", id);
                throw;
            }
        }

        public async Task<OvertimeDto> SubmitAsync(int id)
        {
            try
            {
                var entity = await _overtimeRepo.FindAsync(t => t.Id == id)
                    ?? throw new KeyNotFoundException($"Overtime request ID {id} not found.");

                if (entity.Status != nameof(OvertimeStatus.DRAFT))
                    throw new InvalidOperationException("Only DRAFT overtime requests can be submitted.");

                entity.Status = nameof(OvertimeStatus.SUBMITTED);
                entity.UpdatedDate = DateTime.Now;
                entity.UpdatedBy = _context.Username;

                var updated = await _overtimeRepo.UpdateAsync(entity);
                return _mapper.Map<OvertimeDto>(updated);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error submitting Overtime ID {Id}", id);
                throw;
            }
        }

        public async Task<OvertimeDto> ProcessApprovalAsync(int id, bool isApproved)
        {
            try
            {
                var entity = await _overtimeRepo.FindAsync(t => t.Id == id)
                    ?? throw new KeyNotFoundException($"Overtime request ID {id} not found.");

                if (entity.Status != nameof(OvertimeStatus.SUBMITTED))
                    throw new InvalidOperationException($"Only SUBMITTED overtime requests can be processed (current status: {entity.Status}).");

                entity.Status = isApproved ? nameof(OvertimeStatus.APPROVED) : nameof(OvertimeStatus.REJECTED);
                entity.ApprovedBy = _context.Username ?? "System";
                entity.ApprovedDate = DateTime.Now;
                entity.UpdatedDate = DateTime.Now;
                entity.UpdatedBy = _context.Username;

                await _overtimeRepo.UpdateAsync(entity);

                if (isApproved)
                {
                    await CalculateAndSaveOvertimeAmountAsync(entity);
                }

                return (await GetByIdAsync(id)) ?? _mapper.Map<OvertimeDto>(entity);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing Overtime approval ID {Id}", id);
                throw;
            }
        }

        private async Task CalculateAndSaveOvertimeAmountAsync(TblOvertime overtime)
        {
            var employee = await _employeeRepo.FindAsync(e => e.EmployeeId == overtime.EmployeeId);
            decimal basicSalary = employee?.BasicSalary ?? 0m;
            decimal hourlyRate = basicSalary / 173m;

            string dayCategory = await ResolveDayCategoryAsync(overtime.OvertimeDate, overtime.OvertimeCode);
            decimal hours = overtime.TotalHours;

            decimal hour1Amount = 0m;
            decimal hour2Amount = 0m;
            decimal totalAmount = 0m;

            var activeRates = (await _rateRepo.GetListAsync(r =>
                    r.IsActive == true &&
                    r.DayCategory == dayCategory &&
                    (r.EffectiveDate == null || r.EffectiveDate <= overtime.OvertimeDate)))
                .OrderBy(r => r.HourFrom ?? 0)
                .ToList();

            if (activeRates.Count > 0)
            {
                // Use the latest EffectiveDate set for this DayCategory
                var latestEffectiveDate = activeRates.Max(r => r.EffectiveDate);
                var applicableTiers = activeRates
                    .Where(r => r.EffectiveDate == latestEffectiveDate)
                    .OrderBy(r => r.HourFrom ?? 0)
                    .ToList();

                for (int i = 0; i < applicableTiers.Count; i++)
                {
                    var tier = applicableTiers[i];
                    decimal from = (tier.HourFrom ?? 1) - 1; // 0-based start offset
                    decimal to = tier.HourTo.HasValue ? tier.HourTo.Value : decimal.MaxValue;
                    decimal tierHours = Math.Max(0m, Math.Min(hours, to) - from);
                    decimal tierAmount = Math.Round(tierHours * hourlyRate * (tier.Multiplier ?? 1m), 2);

                    if (i == 0)
                        hour1Amount += tierAmount;
                    else
                        hour2Amount += tierAmount;
                }

                totalAmount = hour1Amount + hour2Amount;
            }
            else if (dayCategory == nameof(OvertimeCategory.WorkingDay))
            {
                decimal firstHours = Math.Min(hours, 1m);
                decimal remainingHours = Math.Max(0m, hours - 1m);
                hour1Amount = Math.Round(firstHours * hourlyRate * 1.5m, 2);
                hour2Amount = Math.Round(remainingHours * hourlyRate * 2.0m, 2);
                totalAmount = hour1Amount + hour2Amount;
            }
            else
            {
                decimal tier1Hours = Math.Min(hours, 8m);
                decimal tier2Hours = Math.Min(Math.Max(0m, hours - 8m), 1m);
                decimal tier3Hours = Math.Max(0m, hours - 9m);
                hour1Amount = Math.Round(tier1Hours * hourlyRate * 2.0m, 2);
                hour2Amount = Math.Round((tier2Hours * hourlyRate * 3.0m) + (tier3Hours * hourlyRate * 4.0m), 2);
                totalAmount = hour1Amount + hour2Amount;
            }

            var existingCalc = await _calculationRepo.FindAsync(c => c.OvertimeId == overtime.Id);
            if (existingCalc == null)
            {
                await _calculationRepo.AddAsync(new TblOvertimeCalculation
                {
                    OvertimeId = overtime.Id,
                    Hour1Amount = hour1Amount,
                    Hour2Amount = hour2Amount,
                    TotalAmount = totalAmount,
                    CalculatedDate = DateTime.Now
                });
            }
            else
            {
                existingCalc.Hour1Amount = hour1Amount;
                existingCalc.Hour2Amount = hour2Amount;
                existingCalc.TotalAmount = totalAmount;
                existingCalc.CalculatedDate = DateTime.Now;
                await _calculationRepo.UpdateAsync(existingCalc);
            }
        }

        private async Task<string> ResolveDayCategoryAsync(DateOnly date, string? overtimeCode = null)
        {
            if (!string.IsNullOrWhiteSpace(overtimeCode))
            {
                var otType = await _overtimeTypeRepo.FindAsync(t => t.OvertimeCode == overtimeCode);
                if (otType != null)
                {
                    if (otType.IsPublicHoliday == true) return nameof(OvertimeCategory.PublicHoliday);
                    if (otType.IsRestDay == true) return nameof(OvertimeCategory.RestDay);
                    if (otType.IsWorkingDay == true) return nameof(OvertimeCategory.WorkingDay);
                }
            }

            var dateTime = date.ToDateTime(TimeOnly.MinValue);
            var holiday = await _holidayRepo.FindAsync(h => h.HolidayDate.Date == dateTime.Date);
            if (holiday != null)
                return nameof(OvertimeCategory.PublicHoliday);

            if (date.DayOfWeek == DayOfWeek.Saturday || date.DayOfWeek == DayOfWeek.Sunday)
                return nameof(OvertimeCategory.RestDay);

            return nameof(OvertimeCategory.WorkingDay);
        }

        private async Task<string> BuildAttendanceNoteAsync(TblOvertime overtime)
        {
            var attendance = await _attendanceRepo.FindAsync(a =>
                a.EmployeeId == overtime.EmployeeId &&
                a.AttendanceDate == overtime.OvertimeDate);

            if (attendance == null)
                return "No attendance record found on this date.";

            if (attendance.ActualTimeOut.HasValue)
            {
                var reqEnd = TimeOnly.FromDateTime(overtime.EndTime);
                if (attendance.ActualTimeOut.Value >= reqEnd)
                    return $"Verified (Clock-Out: {attendance.ActualTimeOut.Value:HH:mm})";

                return $"Warning: Clock-Out ({attendance.ActualTimeOut.Value:HH:mm}) is earlier than Overtime End ({reqEnd:HH:mm})";
            }

            if (attendance.ActualTimeIn.HasValue)
                return $"Clock-In: {attendance.ActualTimeIn.Value:HH:mm} (Clock-Out not recorded yet)";

            return $"Attendance Status: {attendance.AttendanceStatus ?? "-"}";
        }

        private async Task EnrichDtosAsync(List<OvertimeDto> items)
        {
            if (items.Count == 0) return;

            var employeeIds = items.Select(i => i.EmployeeId).Distinct().ToList();
            var overtimeIds = items.Select(i => i.Id).Distinct().ToList();
            var overtimeCodes = items
                .Where(i => !string.IsNullOrWhiteSpace(i.OvertimeCode))
                .Select(i => i.OvertimeCode!)
                .Distinct()
                .ToList();

            var employees = await _employeeRepo.GetListAsync(e => employeeIds.Contains(e.EmployeeId));
            var calculations = await _calculationRepo.GetListAsync(c => overtimeIds.Contains(c.OvertimeId));
            var otTypes = overtimeCodes.Count > 0
                ? await _overtimeTypeRepo.GetListAsync(t => overtimeCodes.Contains(t.OvertimeCode))
                : new List<TblOvertimeType>();

            var empDict = employees.ToDictionary(e => e.EmployeeId, e => e.FullName);
            var calcDict = calculations.ToDictionary(c => c.OvertimeId, c => c.TotalAmount);
            var typeDict = otTypes.ToDictionary(t => t.OvertimeCode, t => t.OvertimeName);

            foreach (var item in items)
            {
                if (empDict.TryGetValue(item.EmployeeId, out var empName))
                    item.EmployeeName = empName;

                if (calcDict.TryGetValue(item.Id, out var amount))
                    item.TotalAmount = amount;

                if (!string.IsNullOrWhiteSpace(item.OvertimeCode) &&
                    typeDict.TryGetValue(item.OvertimeCode, out var otName))
                    item.OvertimeName = otName;
            }
        }
    }
}
