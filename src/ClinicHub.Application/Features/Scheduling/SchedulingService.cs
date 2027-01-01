using System.Globalization;
using System.Security.Cryptography;
using ClinicHub.Application.Common.Interfaces;
using ClinicHub.Application.Common.Models;
using ClinicHub.Application.Common.Options;
using ClinicHub.Application.Common.Validation;
using ClinicHub.Domain.Common;
using ClinicHub.Domain.Entities;
using ClinicHub.Domain.Enums;
using FluentValidation;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ClinicHub.Application.Features.Scheduling;

public sealed class SchedulingService : ISchedulingService
{
    private const int MaxPageSize = 100;
    private static readonly TimeSpan ClinicUtcOffset = TimeSpan.FromHours(7);

    private readonly IScheduleSlotRepository _slotRepository;
    private readonly IAppointmentRepository _appointmentRepository;
    private readonly IDoctorProfileRepository _doctorProfileRepository;
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;
    private readonly BookingPolicyOptions _bookingPolicy;
    private readonly IValidator<CreateScheduleSlotRequest> _createSlotValidator;
    private readonly IValidator<BatchCreateScheduleSlotsRequest> _batchCreateValidator;
    private readonly IValidator<UpdateScheduleSlotRequest> _updateSlotValidator;
    private readonly IValidator<CreateAppointmentRequest> _createAppointmentValidator;
    private readonly IValidator<AdminCreateAppointmentRequest> _adminCreateAppointmentValidator;
    private readonly ILogger<SchedulingService> _logger;

    public SchedulingService(
        IScheduleSlotRepository slotRepository,
        IAppointmentRepository appointmentRepository,
        IDoctorProfileRepository doctorProfileRepository,
        IUserRepository userRepository,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider,
        IOptions<BookingPolicyOptions> bookingPolicyOptions,
        IValidator<CreateScheduleSlotRequest> createSlotValidator,
        IValidator<BatchCreateScheduleSlotsRequest> batchCreateValidator,
        IValidator<UpdateScheduleSlotRequest> updateSlotValidator,
        IValidator<CreateAppointmentRequest> createAppointmentValidator,
        IValidator<AdminCreateAppointmentRequest> adminCreateAppointmentValidator,
        ILogger<SchedulingService> logger)
    {
        _slotRepository = slotRepository;
        _appointmentRepository = appointmentRepository;
        _doctorProfileRepository = doctorProfileRepository;
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
        _bookingPolicy = bookingPolicyOptions.Value;
        _createSlotValidator = createSlotValidator;
        _batchCreateValidator = batchCreateValidator;
        _updateSlotValidator = updateSlotValidator;
        _createAppointmentValidator = createAppointmentValidator;
        _adminCreateAppointmentValidator = adminCreateAppointmentValidator;
        _logger = logger;
    }

    public async Task<Result<IReadOnlyList<ScheduleSlotDto>>> GetDoctorScheduleSlotsAsync(
        long actorUserId,
        bool isAdmin,
        long? doctorId,
        DateOnly? fromDate,
        DateOnly? toDate,
        CancellationToken cancellationToken = default)
    {
        Result<long> targetDoctorResult = await ResolveDoctorProfileIdAsync(
            actorUserId,
            isAdmin,
            doctorId,
            cancellationToken);

        if (targetDoctorResult.IsFailure)
        {
            return Result.Failure<IReadOnlyList<ScheduleSlotDto>>(targetDoctorResult.Error);
        }

        DateOnly today = GetClinicToday();
        DateOnly start = fromDate ?? today;
        DateOnly end = toDate ?? start.AddDays(14);
        if (end < start)
        {
            return Result.Failure<IReadOnlyList<ScheduleSlotDto>>(
                Error.Validation("schedule.invalid_date_range", "Ngày kết thúc phải lớn hơn hoặc bằng ngày bắt đầu."));
        }

        IReadOnlyList<ScheduleSlot> slots = await _slotRepository.GetByDoctorAndDateRangeAsync(
            targetDoctorResult.Value,
            start,
            end,
            status: null,
            cancellationToken);

        return Result.Success<IReadOnlyList<ScheduleSlotDto>>(
            slots.Select(MapSlotToDto).ToList());
    }

    public async Task<Result<ScheduleSlotDto>> CreateScheduleSlotAsync(
        long actorUserId,
        bool isAdmin,
        CreateScheduleSlotRequest request,
        CancellationToken cancellationToken = default)
    {
        Error? validationError = await ValidationHelper.ValidateAsync(_createSlotValidator, request, cancellationToken);
        if (validationError is not null)
        {
            return Result.Failure<ScheduleSlotDto>(validationError);
        }

        Result<long> targetDoctorResult = await ResolveDoctorProfileIdAsync(
            actorUserId,
            isAdmin,
            request.DoctorId,
            cancellationToken);

        if (targetDoctorResult.IsFailure)
        {
            return Result.Failure<ScheduleSlotDto>(targetDoctorResult.Error);
        }

        long targetDoctorId = targetDoctorResult.Value;
        DateTimeOffset utcNow = _timeProvider.GetUtcNow();

        if (request.StartTimeUtc <= utcNow)
        {
            return Result.Failure<ScheduleSlotDto>(
                Error.Validation("schedule.past_time", "Không thể tạo khung giờ ở quá khứ."));
        }

        bool hasOverlap = await _slotRepository.HasOverlappingSlotAsync(
            targetDoctorId,
            request.StartTimeUtc,
            request.EndTimeUtc,
            excludeSlotId: null,
            cancellationToken);

        if (hasOverlap)
        {
            return Result.Failure<ScheduleSlotDto>(
                Error.Conflict("schedule.slot_overlap", "Khung giờ này bị trùng với một khung giờ khác đã tồn tại."));
        }

        ScheduleSlot slot = ScheduleSlot.Create(
            targetDoctorId,
            request.WorkDate,
            request.StartTimeUtc,
            request.EndTimeUtc,
            utcNow);

        await _slotRepository.AddAsync(slot, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        ScheduleSlot? saved = await _slotRepository.GetByIdWithDoctorAsync(slot.Id, cancellationToken);
        return Result.Success<ScheduleSlotDto>(MapSlotToDto(saved ?? slot));
    }

    public async Task<Result<BatchCreateSlotsResultDto>> BatchCreateScheduleSlotsAsync(
        long actorUserId,
        bool isAdmin,
        BatchCreateScheduleSlotsRequest request,
        CancellationToken cancellationToken = default)
    {
        Error? validationError = await ValidationHelper.ValidateAsync(_batchCreateValidator, request, cancellationToken);
        if (validationError is not null)
        {
            return Result.Failure<BatchCreateSlotsResultDto>(validationError);
        }

        if (!TimeOnly.TryParseExact(request.StartTimeLocal, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out TimeOnly startLocal) ||
            !TimeOnly.TryParseExact(request.EndTimeLocal, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out TimeOnly endLocal))
        {
            return Result.Failure<BatchCreateSlotsResultDto>(
                Error.Validation("schedule.invalid_time_format", "Giờ bắt đầu/kết thúc phải đúng định dạng HH:mm."));
        }

        if (endLocal <= startLocal)
        {
            return Result.Failure<BatchCreateSlotsResultDto>(
                Error.Validation("schedule.invalid_time_range", "Giờ kết thúc phải sau giờ bắt đầu."));
        }

        Result<long> targetDoctorResult = await ResolveDoctorProfileIdAsync(
            actorUserId,
            isAdmin,
            request.DoctorId,
            cancellationToken);

        if (targetDoctorResult.IsFailure)
        {
            return Result.Failure<BatchCreateSlotsResultDto>(targetDoctorResult.Error);
        }

        long targetDoctorId = targetDoctorResult.Value;
        DateTimeOffset utcNow = _timeProvider.GetUtcNow();

        DateTimeOffset shiftStartUtc = ToUtcOffset(request.WorkDate, startLocal);
        DateTimeOffset shiftEndUtc = ToUtcOffset(request.WorkDate, endLocal);
        TimeSpan duration = TimeSpan.FromMinutes(request.SlotDurationMinutes);

        IReadOnlyList<ScheduleSlot> existingSlots = await _slotRepository.GetByDoctorAndDateRangeAsync(
            targetDoctorId,
            request.WorkDate,
            request.WorkDate,
            status: null,
            cancellationToken);

        var createdSlots = new List<ScheduleSlot>();
        int skippedCount = 0;

        for (DateTimeOffset cursor = shiftStartUtc; cursor + duration <= shiftEndUtc; cursor += duration)
        {
            DateTimeOffset slotEnd = cursor + duration;
            if (cursor <= utcNow)
            {
                skippedCount++;
                continue;
            }

            bool overlaps = existingSlots.Any(s => cursor < s.EndTimeUtc && slotEnd > s.StartTimeUtc);
            if (overlaps)
            {
                skippedCount++;
                continue;
            }

            createdSlots.Add(ScheduleSlot.Create(targetDoctorId, request.WorkDate, cursor, slotEnd, utcNow));
        }

        if (createdSlots.Count > 0)
        {
            await _slotRepository.AddRangeAsync(createdSlots, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        IReadOnlyList<ScheduleSlot> reloaded = createdSlots.Count == 0
            ? []
            : await _slotRepository.GetByDoctorAndDateRangeAsync(
                targetDoctorId,
                request.WorkDate,
                request.WorkDate,
                status: null,
                cancellationToken);

        var createdIds = createdSlots.Select(s => s.Id).ToHashSet();
        var dtos = reloaded.Where(s => createdIds.Contains(s.Id)).Select(MapSlotToDto).ToList();

        return Result.Success<BatchCreateSlotsResultDto>(
            new BatchCreateSlotsResultDto(dtos.Count, skippedCount, dtos));
    }

    public async Task<Result<ScheduleSlotDto>> UpdateScheduleSlotAsync(
        long actorUserId,
        bool isAdmin,
        long slotId,
        UpdateScheduleSlotRequest request,
        CancellationToken cancellationToken = default)
    {
        Error? validationError = await ValidationHelper.ValidateAsync(_updateSlotValidator, request, cancellationToken);
        if (validationError is not null)
        {
            return Result.Failure<ScheduleSlotDto>(validationError);
        }

        ScheduleSlot? slot = await _slotRepository.GetByIdWithDoctorAsync(slotId, cancellationToken);
        if (slot is null)
        {
            return Result.Failure<ScheduleSlotDto>(
                Error.NotFound("schedule.slot_not_found", "Không tìm thấy khung giờ làm việc."));
        }

        if (!isAdmin)
        {
            DoctorProfile? doctorProfile = await _doctorProfileRepository.GetByUserIdAsync(actorUserId, cancellationToken);
            if (doctorProfile is null || slot.DoctorId != doctorProfile.Id)
            {
                return Result.Failure<ScheduleSlotDto>(
                    Error.Forbidden("schedule.forbidden", "Bạn không có quyền chỉnh sửa khung giờ của bác sĩ khác."));
            }
        }

        if (slot.Status == ScheduleSlotStatus.Booked)
        {
            return Result.Failure<ScheduleSlotDto>(
                Error.Conflict("schedule.slot_booked", "Không thể sửa khung giờ đã có bệnh nhân đặt lịch."));
        }

        DateTimeOffset utcNow = _timeProvider.GetUtcNow();

        if (request.StartTimeUtc.HasValue && request.EndTimeUtc.HasValue)
        {
            bool hasOverlap = await _slotRepository.HasOverlappingSlotAsync(
                slot.DoctorId,
                request.StartTimeUtc.Value,
                request.EndTimeUtc.Value,
                excludeSlotId: slot.Id,
                cancellationToken);

            if (hasOverlap)
            {
                return Result.Failure<ScheduleSlotDto>(
                    Error.Conflict("schedule.slot_overlap", "Khung giờ cập nhật bị trùng với một khung giờ khác."));
            }

            slot.UpdateTimeRange(request.StartTimeUtc.Value, request.EndTimeUtc.Value, utcNow);
        }

        if (request.IsLocked.HasValue)
        {
            if (request.IsLocked.Value)
            {
                slot.Lock(utcNow);
            }
            else
            {
                slot.Unlock(utcNow);
            }
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success<ScheduleSlotDto>(MapSlotToDto(slot));
    }

    public async Task<Result> DeleteScheduleSlotAsync(
        long actorUserId,
        bool isAdmin,
        long slotId,
        CancellationToken cancellationToken = default)
    {
        ScheduleSlot? slot = await _slotRepository.GetByIdWithDoctorAsync(slotId, cancellationToken);
        if (slot is null)
        {
            return Result.Failure(
                Error.NotFound("schedule.slot_not_found", "Không tìm thấy khung giờ làm việc."));
        }

        if (!isAdmin)
        {
            DoctorProfile? doctorProfile = await _doctorProfileRepository.GetByUserIdAsync(actorUserId, cancellationToken);
            if (doctorProfile is null || slot.DoctorId != doctorProfile.Id)
            {
                return Result.Failure(
                    Error.Forbidden("schedule.forbidden", "Bạn không có quyền xóa khung giờ của bác sĩ khác."));
            }
        }

        if (slot.Status == ScheduleSlotStatus.Booked ||
            await _appointmentRepository.HasActiveAppointmentForSlotAsync(slot.Id, cancellationToken))
        {
            return Result.Failure(
                Error.Conflict("schedule.slot_booked", "Không thể xóa khung giờ đã có lịch hẹn."));
        }

        _slotRepository.Remove(slot);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result<IReadOnlyList<ScheduleSlotDto>>> GetAvailableSlotsByDoctorAsync(
        long doctorId,
        DateOnly date,
        CancellationToken cancellationToken = default)
    {
        if (doctorId <= 0)
        {
            return Result.Failure<IReadOnlyList<ScheduleSlotDto>>(
                Error.Validation("schedule.invalid_doctor", "Mã bác sĩ không hợp lệ."));
        }

        DateTimeOffset utcNow = _timeProvider.GetUtcNow();
        IReadOnlyList<ScheduleSlot> slots = await _slotRepository.GetByDoctorAndDateRangeAsync(
            doctorId,
            date,
            date,
            ScheduleSlotStatus.Available,
            cancellationToken);

        var availableFutureSlots = slots
            .Where(s => s.StartTimeUtc > utcNow)
            .Select(MapSlotToDto)
            .ToList();

        return Result.Success<IReadOnlyList<ScheduleSlotDto>>(availableFutureSlots);
    }

    public async Task<Result<AppointmentDto>> BookAppointmentAsync(
        long patientUserId,
        CreateAppointmentRequest request,
        CancellationToken cancellationToken = default)
    {
        Error? validationError = await ValidationHelper.ValidateAsync(_createAppointmentValidator, request, cancellationToken);
        if (validationError is not null)
        {
            return Result.Failure<AppointmentDto>(validationError);
        }

        DateTimeOffset utcNow = _timeProvider.GetUtcNow();
        User? patient = await _userRepository.GetByIdAsync(patientUserId, cancellationToken);
        if (patient is null)
        {
            return Result.Failure<AppointmentDto>(
                Error.NotFound("user.not_found", "Không tìm thấy thông tin bệnh nhân."));
        }

        if (patient.IsBookingLocked(utcNow))
        {
            var extensions = new Dictionary<string, object?>
            {
                ["bookingLockedUntilUtc"] = patient.BookingLockedUntil,
                ["lateCancelCount"] = patient.LateCancelCount
            };

            return Result.Failure<AppointmentDto>(
                Error.Forbidden(
                    "booking.user_locked",
                    $"Tài khoản của bạn đang bị tạm khóa đặt lịch đến {patient.BookingLockedUntil:dd/MM/yyyy HH:mm} UTC do hủy lịch sát giờ nhiều lần.",
                    extensions));
        }

        return await CreateAppointmentInternalAsync(
            patientUserId,
            request.ScheduleSlotId,
            request.MedicalServiceId,
            request.SymptomsNote,
            utcNow,
            cancellationToken);
    }

    public async Task<Result<PagedResult<AppointmentDto>>> GetMyAppointmentsAsync(
        long patientUserId,
        string? tab,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        int normalizedPage = Math.Max(1, page);
        int normalizedPageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        bool? upcomingOnly = tab?.Trim().ToLowerInvariant() switch
        {
            "upcoming" => true,
            "history" => false,
            _ => null
        };

        (IReadOnlyList<Appointment> items, int totalCount) = await _appointmentRepository.GetPatientAppointmentsAsync(
            patientUserId,
            upcomingOnly,
            normalizedPage,
            normalizedPageSize,
            cancellationToken);

        DateTimeOffset utcNow = _timeProvider.GetUtcNow();
        IReadOnlyList<AppointmentDto> dtos = items.Select(a => MapAppointmentToDto(a, utcNow)).ToList();

        return Result.Success<PagedResult<AppointmentDto>>(
            new PagedResult<AppointmentDto>(dtos, totalCount, normalizedPage, normalizedPageSize));
    }

    public async Task<Result<CancelAppointmentResultDto>> CancelMyAppointmentAsync(
        long patientUserId,
        long appointmentId,
        CancelAppointmentRequest request,
        CancellationToken cancellationToken = default)
    {
        Appointment? appointment = await _appointmentRepository.GetByIdWithDetailsAsync(appointmentId, cancellationToken);
        if (appointment is null)
        {
            return Result.Failure<CancelAppointmentResultDto>(
                Error.NotFound("appointment.not_found", "Không tìm thấy lịch hẹn."));
        }

        if (appointment.PatientId != patientUserId)
        {
            return Result.Failure<CancelAppointmentResultDto>(
                Error.Forbidden("appointment.forbidden", "Bạn không có quyền hủy lịch hẹn của người khác."));
        }

        if (appointment.Status != AppointmentStatus.Confirmed)
        {
            return Result.Failure<CancelAppointmentResultDto>(
                Error.Conflict("appointment.cannot_cancel", "Chỉ có thể hủy lịch hẹn đang ở trạng thái Đã xác nhận."));
        }

        DateTimeOffset utcNow = _timeProvider.GetUtcNow();
        TimeSpan timeUntilStart = appointment.StartTimeUtc - utcNow;
        bool isLateCancel = timeUntilStart < TimeSpan.FromHours(_bookingPolicy.LateCancelThresholdHours);

        User? patient = await _userRepository.GetByIdAsync(patientUserId, cancellationToken);
        if (patient is null)
        {
            return Result.Failure<CancelAppointmentResultDto>(
                Error.NotFound("user.not_found", "Không tìm thấy thông tin bệnh nhân."));
        }

        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            appointment.Cancel(utcNow, request.Reason);

            if (appointment.ScheduleSlotId.HasValue)
            {
                ScheduleSlot? slot = await _slotRepository.GetByIdAsync(appointment.ScheduleSlotId.Value, ct);
                slot?.ReleaseBooking(utcNow);
            }

            if (isLateCancel)
            {
                patient.IncrementLateCancelCount(
                    utcNow,
                    _bookingPolicy.LateCancelLockThreshold,
                    _bookingPolicy.BookingLockDurationDays,
                    _bookingPolicy.LateCancelRollingWindowDays);
            }

            await _unitOfWork.SaveChangesAsync(ct);
        }, cancellationToken);

        _logger.LogInformation(
            "Patient {PatientId} cancelled appointment {AppointmentId}. IsLateCancel={IsLateCancel}, LateCancelCount={LateCancelCount}",
            patientUserId,
            appointmentId,
            isLateCancel,
            patient.LateCancelCount);

        return Result.Success<CancelAppointmentResultDto>(new CancelAppointmentResultDto(
            appointment.Id,
            appointment.AppointmentCode,
            appointment.Status,
            isLateCancel,
            patient.LateCancelCount,
            patient.BookingLockedUntil));
    }

    public async Task<Result<PagedResult<AppointmentDto>>> GetAdminAppointmentsAsync(
        DateOnly? date,
        AppointmentStatus? status,
        long? doctorId,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        int normalizedPage = Math.Max(1, page);
        int normalizedPageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        (IReadOnlyList<Appointment> items, int totalCount) = await _appointmentRepository.GetAdminAppointmentsAsync(
            date,
            status,
            doctorId,
            search,
            normalizedPage,
            normalizedPageSize,
            cancellationToken);

        DateTimeOffset utcNow = _timeProvider.GetUtcNow();
        IReadOnlyList<AppointmentDto> dtos = items.Select(a => MapAppointmentToDto(a, utcNow)).ToList();

        return Result.Success<PagedResult<AppointmentDto>>(
            new PagedResult<AppointmentDto>(dtos, totalCount, normalizedPage, normalizedPageSize));
    }

    public async Task<Result<AppointmentDto>> AdminCreateAppointmentAsync(
        long adminUserId,
        AdminCreateAppointmentRequest request,
        CancellationToken cancellationToken = default)
    {
        Error? validationError = await ValidationHelper.ValidateAsync(_adminCreateAppointmentValidator, request, cancellationToken);
        if (validationError is not null)
        {
            return Result.Failure<AppointmentDto>(validationError);
        }

        User? patient = await _userRepository.GetByIdAsync(request.PatientId, cancellationToken);
        if (patient is null || patient.Role != UserRole.PATIENT)
        {
            return Result.Failure<AppointmentDto>(
                Error.NotFound("patient.not_found", "Không tìm thấy tài khoản bệnh nhân hợp lệ."));
        }

        DateTimeOffset utcNow = _timeProvider.GetUtcNow();
        _logger.LogInformation("Admin {AdminUserId} creating appointment on behalf of patient {PatientId}", adminUserId, request.PatientId);

        return await CreateAppointmentInternalAsync(
            request.PatientId,
            request.ScheduleSlotId,
            request.MedicalServiceId,
            request.SymptomsNote,
            utcNow,
            cancellationToken);
    }

    public async Task<Result<AppointmentDto>> AdminUpdateAppointmentStatusAsync(
        long adminUserId,
        long appointmentId,
        AdminUpdateAppointmentStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        Appointment? appointment = await _appointmentRepository.GetByIdWithDetailsAsync(appointmentId, cancellationToken);
        if (appointment is null)
        {
            return Result.Failure<AppointmentDto>(
                Error.NotFound("appointment.not_found", "Không tìm thấy lịch hẹn."));
        }

        DateTimeOffset utcNow = _timeProvider.GetUtcNow();

        try
        {
            await _unitOfWork.ExecuteInTransactionAsync(async ct =>
            {
                switch (request.Status)
                {
                    case AppointmentStatus.CheckedIn:
                        appointment.CheckIn(utcNow);
                        break;
                    case AppointmentStatus.Completed:
                        appointment.Complete(utcNow);
                        break;
                    case AppointmentStatus.Cancelled:
                        appointment.Cancel(utcNow, request.Reason);
                        if (appointment.ScheduleSlotId.HasValue)
                        {
                            ScheduleSlot? slot = await _slotRepository.GetByIdAsync(appointment.ScheduleSlotId.Value, ct);
                            slot?.ReleaseBooking(utcNow);
                        }
                        break;
                    case AppointmentStatus.NoShow:
                        appointment.MarkNoShow(utcNow);
                        if (appointment.ScheduleSlotId.HasValue)
                        {
                            ScheduleSlot? slot = await _slotRepository.GetByIdAsync(appointment.ScheduleSlotId.Value, ct);
                            slot?.ReleaseBooking(utcNow);
                        }
                        break;
                    default:
                        throw new InvalidOperationException($"Unsupported status transition to '{request.Status}'.");
                }

                await _unitOfWork.SaveChangesAsync(ct);
            }, cancellationToken);
        }
        catch (InvalidOperationException ex)
        {
            return Result.Failure<AppointmentDto>(
                Error.Conflict("appointment.invalid_status_transition", ex.Message));
        }

        _logger.LogInformation(
            "Admin {AdminUserId} updated appointment {AppointmentId} status to {Status}",
            adminUserId,
            appointmentId,
            request.Status);

        Appointment? updated = await _appointmentRepository.GetByIdWithDetailsAsync(appointmentId, cancellationToken);
        return Result.Success<AppointmentDto>(MapAppointmentToDto(updated ?? appointment, utcNow));
    }

    private async Task<Result<AppointmentDto>> CreateAppointmentInternalAsync(
        long patientId,
        long scheduleSlotId,
        long? medicalServiceId,
        string? symptomsNote,
        DateTimeOffset utcNow,
        CancellationToken cancellationToken)
    {
        ScheduleSlot? slot = await _slotRepository.GetByIdWithDoctorAsync(scheduleSlotId, cancellationToken);
        if (slot is null)
        {
            return Result.Failure<AppointmentDto>(
                Error.NotFound("schedule.slot_not_found", "Không tìm thấy khung giờ khám."));
        }

        if (slot.StartTimeUtc <= utcNow)
        {
            return Result.Failure<AppointmentDto>(
                Error.Validation("schedule.slot_expired", "Khung giờ khám này đã qua thời gian bắt đầu."));
        }

        if (slot.Status != ScheduleSlotStatus.Available ||
            await _appointmentRepository.HasActiveAppointmentForSlotAsync(slot.Id, cancellationToken))
        {
            return Result.Failure<AppointmentDto>(
                Error.Conflict("slot.already_booked", "Khung giờ này đã có người đặt hoặc đang bị khóa. Vui lòng chọn khung giờ khác."));
        }

        Appointment? createdAppointment = null;
        bool savedWithoutConflict = true;

        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            slot.MarkBooked(utcNow);

            string appointmentCode = GenerateAppointmentCode(slot.WorkDate);
            createdAppointment = Appointment.Create(
                appointmentCode,
                patientId,
                slot.DoctorId,
                slot.WorkDate,
                slot.StartTimeUtc,
                slot.EndTimeUtc,
                utcNow,
                medicalServiceId,
                symptomsNote,
                scheduleSlotId: slot.Id);

            await _appointmentRepository.AddAsync(createdAppointment, ct);
            savedWithoutConflict = await _unitOfWork.TrySaveChangesAsync(ct);
        }, cancellationToken);

        if (!savedWithoutConflict || createdAppointment is null)
        {
            return Result.Failure<AppointmentDto>(
                Error.Conflict("slot.already_booked", "Khung giờ này vừa được bệnh nhân khác đặt. Vui lòng chọn khung giờ khác."));
        }

        Appointment? reloaded = await _appointmentRepository.GetByIdWithDetailsAsync(createdAppointment.Id, cancellationToken);
        return Result.Success<AppointmentDto>(MapAppointmentToDto(reloaded ?? createdAppointment, utcNow));
    }

    private async Task<Result<long>> ResolveDoctorProfileIdAsync(
        long actorUserId,
        bool isAdmin,
        long? requestedDoctorId,
        CancellationToken cancellationToken)
    {
        if (isAdmin)
        {
            if (!requestedDoctorId.HasValue || requestedDoctorId.Value <= 0)
            {
                return Result.Failure<long>(
                    Error.Validation("schedule.doctor_required", "Vui lòng chọn bác sĩ."));
            }

            return Result.Success<long>(requestedDoctorId.Value);
        }

        DoctorProfile? profile = await _doctorProfileRepository.GetByUserIdAsync(actorUserId, cancellationToken);
        if (profile is null)
        {
            return Result.Failure<long>(
                Error.NotFound("doctor.profile_not_found", "Không tìm thấy hồ sơ bác sĩ cho tài khoản này."));
        }

        return Result.Success<long>(profile.Id);
    }

    private DateOnly GetClinicToday()
    {
        DateTimeOffset clinicNow = _timeProvider.GetUtcNow().ToOffset(ClinicUtcOffset);
        return DateOnly.FromDateTime(clinicNow.DateTime);
    }

    private static DateTimeOffset ToUtcOffset(DateOnly date, TimeOnly time)
    {
        DateTime unspecified = date.ToDateTime(time);
        var local = new DateTimeOffset(unspecified, ClinicUtcOffset);
        return local.ToUniversalTime();
    }

    private static string GenerateAppointmentCode(DateOnly date)
    {
        string randomHex = Convert.ToHexString(RandomNumberGenerator.GetBytes(3));
        return $"APT-{date:yyyyMMdd}-{randomHex}";
    }

    private static ScheduleSlotDto MapSlotToDto(ScheduleSlot slot) =>
        new(
            slot.Id,
            slot.DoctorId,
            slot.Doctor?.User?.FullName ?? $"Bác sĩ #{slot.DoctorId}",
            slot.WorkDate,
            slot.StartTimeUtc,
            slot.EndTimeUtc,
            slot.Status);

    private AppointmentDto MapAppointmentToDto(Appointment appointment, DateTimeOffset utcNow)
    {
        bool isLateCancelWindow = appointment.Status == AppointmentStatus.Confirmed &&
            (appointment.StartTimeUtc - utcNow) < TimeSpan.FromHours(_bookingPolicy.LateCancelThresholdHours);

        return new AppointmentDto(
            appointment.Id,
            appointment.AppointmentCode,
            appointment.PatientId,
            appointment.Patient?.FullName ?? $"Bệnh nhân #{appointment.PatientId}",
            appointment.Patient?.Phone,
            appointment.DoctorId,
            appointment.Doctor?.User?.FullName ?? $"Bác sĩ #{appointment.DoctorId}",
            null,
            appointment.ScheduleSlotId,
            appointment.MedicalServiceId,
            appointment.MedicalService?.Name,
            appointment.AppointmentDate,
            appointment.StartTimeUtc,
            appointment.EndTimeUtc,
            appointment.Status,
            appointment.PaymentStatus,
            appointment.PaidAt,
            appointment.SymptomsNote,
            appointment.CheckedInAt,
            appointment.CompletedAt,
            appointment.CancelledAt,
            appointment.CancelReason,
            appointment.MedicalRecord?.Id,
            appointment.MedicalRecord?.IsFinalized ?? false,
            isLateCancelWindow,
            appointment.CreatedAt);
    }
}
