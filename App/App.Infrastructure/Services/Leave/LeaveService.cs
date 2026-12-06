using App.Application.Interfaces.Repositories;
using App.Application.Interfaces.Services;
using App.Application.Interfaces.Services.Leave;
using App.Application.Interfaces.Services.Masters;
using App.Domain.Entities;
using App.Domain.Models.Dto.Leave;
using App.Domain.Models.Dto.Masters;
using App.Domain.Models.Request;
using App.Domain.Models.Response;
using App.Infrastructure.Extensions;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace App.Infrastructure.Services.Leave
{
    public class LeaveService : ILeaveService
    {
        private readonly IMapper _mapper;
        private readonly IGenericRepository<TblLeaveRequest> _leaveRepo;
        private readonly IGenericRepository<VwLeaveRequest> _vwLeaveRequest;
        private readonly IGenericRepository<TblEmployee> _employeeRepo;
        private readonly ILogger<LeaveService> _logger;
        private readonly IContextService _userService;

        public LeaveService(IGenericRepository<TblLeaveRequest> leaveRepo,
            IGenericRepository<VwLeaveRequest> vwLeaveRequest,
            IGenericRepository<TblEmployee> employeeRepo,
            IMapper mapper,
            ILogger<LeaveService> logger,
            IContextService userService)
        {
            _leaveRepo = leaveRepo;
            _vwLeaveRequest = vwLeaveRequest;
            _employeeRepo = employeeRepo;
            _mapper = mapper;
            _logger = logger;
            _userService = userService;
        }

        public async Task<int> DeleteAsync(long id)
        {
            try
            {
                var entityItem = await _leaveRepo.FindAsync(t => t.Id == id)
                      ?? throw new KeyNotFoundException($"Leave with ID {id} not found");

                if (entityItem.ApprovalStatus != null)
                {
                    throw new InvalidOperationException("Leave request has already been processed and cannot be deleted.");
                }

                return await _leaveRepo.Remove(entityItem);
            }
            catch (DbUpdateException ex)
            {
                _logger.LogWarning(ex, $"Delete blocked by FK for Leave ID : {id}");
                throw new Exception(
                    $"Oops, this record (ID: {id}) is used by another configuration and cannot be deleted.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting Leave with ID {id}", id);
                throw;
            }
        }

        public async Task<LeaveDto> GetByCodeAsync(long Id)
        {
            try
            {
                var entityItem = await _vwLeaveRequest.FindAsync(t => t.Id == Id);
                return _mapper.Map<LeaveDto>(entityItem);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving Leave with Id {Id}", Id);
                throw;
            }
        }

        public async Task<PagedResponse<LeaveDto>> GetPagedAsync(DataTableRequest model)
        {
            try
            {
                var entityResult = await _vwLeaveRequest.GetPagedAsync(model);
                return entityResult.MapPaged<VwLeaveRequest, LeaveDto>(_mapper, model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving paged Leave data");
                throw;
            }
        }

        public async Task<PagedResponse<LeaveDto>> GetPagedApprovalAsync(DataTableRequest model, string? statusFilter = null)
        {
            try
            {
                var filter = (statusFilter ?? "pending").Trim().ToLowerInvariant();
                var entityResult = filter switch
                {
                    "approved" => await _vwLeaveRequest.GetPagedAsync(t => t.ApprovalStatus == true, model),
                    "rejected" => await _vwLeaveRequest.GetPagedAsync(t => t.ApprovalStatus == false, model),
                    "all" => await _vwLeaveRequest.GetPagedAsync(model),
                    _ => await _vwLeaveRequest.GetPagedAsync(t => t.ApprovalStatus == null, model)
                };
                return entityResult.MapPaged<VwLeaveRequest, LeaveDto>(_mapper, model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving paged Leave Approval data");
                throw;
            }
        }

        public async Task<List<LeaveDto>> GetListAsync()
        {
            try
            {
                var entityList = await _leaveRepo.GetListAsync();
                return _mapper.Map<List<LeaveDto>>(entityList);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving Leave list");
                throw;
            }
        }

        public async Task<LeaveDto> SaveAsync(LeaveDto model)
        {
            try
            {
                if (model.EndDate < model.StartDate)
                {
                    throw new ArgumentException("End Date cannot be earlier than Start Date.");
                }

                int totalDays = model.EndDate.DayNumber - model.StartDate.DayNumber + 1;

                if (model.Id == 0)
                {
                    // Try to resolve employee's current branch/department when creating a new leave
                    string branchCode = model.BranchCode;
                    string departmentCode = model.DepartmentCode;
                    if (model.EmployeeId != 0)
                    {
                        var employee = await _employeeRepo.FindAsync(e => e.EmployeeId == model.EmployeeId);
                        if (employee != null)
                        {
                            // Employee.Department may contain a code or name depending on data model.
                            // Prefer employee.Department when model did not provide a department.
                            if (string.IsNullOrWhiteSpace(departmentCode) && !string.IsNullOrWhiteSpace(employee.Department))
                                departmentCode = employee.Department!;
                        }
                    }

                    TblLeaveRequest item = new TblLeaveRequest
                    {
                        BranchCode = branchCode,
                        DepartmentCode = departmentCode,
                        EmployeeId = model.EmployeeId,
                        LeaveTypeCode = model.LeaveTypeCode,
                        StartDate = model.StartDate,
                        EndDate = model.EndDate,
                        TotalDays = totalDays,
                        Reason = model.Reason,
                        CreatedDate = DateTime.Now,
                        CreatedBy = _userService.Username,
                        ApprovalStatus = null
                    };
                    var addedEntity = await _leaveRepo.AddAsync(item);
                    return _mapper.Map<LeaveDto>(addedEntity);
                }
                else
                {
                    var entityItem = await _leaveRepo.FindAsync(t => t.Id == model.Id)
                        ?? throw new KeyNotFoundException($"Leave Request with ID {model.Id} not found.");

                    if (entityItem.ApprovalStatus != null)
                    {
                        throw new InvalidOperationException("Leave request has already been processed and cannot be edited.");
                    }

                    entityItem.BranchCode = model.BranchCode;
                    entityItem.DepartmentCode = model.DepartmentCode;
                    entityItem.EmployeeId = model.EmployeeId;
                    entityItem.LeaveTypeCode = model.LeaveTypeCode;
                    entityItem.StartDate = model.StartDate;
                    entityItem.EndDate = model.EndDate;
                    entityItem.TotalDays = totalDays;
                    entityItem.Reason = model.Reason;
                    entityItem.UpdatedDate = DateTime.Now;
                    entityItem.UpdatedBy = _userService.Username;

                    var updatedEntity = await _leaveRepo.UpdateAsync(entityItem);
                    return _mapper.Map<LeaveDto>(updatedEntity);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving Leave");
                throw;
            }
        }

        public async Task<LeaveDto> ProcessApprovalAsync(long id, bool isApproved)
        {
            try
            {
                var entityItem = await _leaveRepo.FindAsync(t => t.Id == id)
                    ?? throw new KeyNotFoundException($"Leave Request with ID {id} not found.");

                if (entityItem.ApprovalStatus != null)
                {
                    throw new InvalidOperationException("Leave request has already been processed.");
                }

                // Resolve approver's EmployeeId if the logged-in user is linked to an employee record
                long? approverEmployeeId = null;
                if (!string.IsNullOrWhiteSpace(_userService.Email) || !string.IsNullOrWhiteSpace(_userService.Username))
                {
                    var approver = await _employeeRepo.FindAsync(e =>
                        (!string.IsNullOrWhiteSpace(_userService.Email) && e.Email == _userService.Email) ||
                        (!string.IsNullOrWhiteSpace(_userService.Username) && e.EmployeeCode == _userService.Username));
                    if (approver != null)
                    {
                        approverEmployeeId = approver.EmployeeId;
                    }
                }

                entityItem.ApprovalStatus = isApproved;
                entityItem.ApprovedBy = approverEmployeeId;
                entityItem.ApprovedDate = DateTime.Now;
                entityItem.UpdatedDate = DateTime.Now;
                entityItem.UpdatedBy = _userService.Username;

                await _leaveRepo.UpdateAsync(entityItem);

                var viewItem = await _vwLeaveRequest.FindAsync(t => t.Id == id);
                return viewItem != null
                    ? _mapper.Map<LeaveDto>(viewItem)
                    : _mapper.Map<LeaveDto>(entityItem);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing approval for Leave Request ID {Id}", id);
                throw;
            }
        }
    }
}
