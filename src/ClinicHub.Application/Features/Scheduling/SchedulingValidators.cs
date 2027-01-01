using FluentValidation;

namespace ClinicHub.Application.Features.Scheduling;

public sealed class CreateScheduleSlotRequestValidator : AbstractValidator<CreateScheduleSlotRequest>
{
    public CreateScheduleSlotRequestValidator()
    {
        RuleFor(x => x.EndTimeUtc)
            .GreaterThan(x => x.StartTimeUtc)
            .WithMessage("Thời gian kết thúc phải sau thời gian bắt đầu.");
    }
}

public sealed class BatchCreateScheduleSlotsRequestValidator : AbstractValidator<BatchCreateScheduleSlotsRequest>
{
    public BatchCreateScheduleSlotsRequestValidator()
    {
        RuleFor(x => x.StartTimeLocal)
            .NotEmpty()
            .Matches(@"^\d{2}:\d{2}$")
            .WithMessage("Giờ bắt đầu phải có định dạng HH:mm.");

        RuleFor(x => x.EndTimeLocal)
            .NotEmpty()
            .Matches(@"^\d{2}:\d{2}$")
            .WithMessage("Giờ kết thúc phải có định dạng HH:mm.");

        RuleFor(x => x.SlotDurationMinutes)
            .InclusiveBetween(10, 120)
            .WithMessage("Thời lượng mỗi khung giờ phải từ 10 đến 120 phút.");
    }
}

public sealed class UpdateScheduleSlotRequestValidator : AbstractValidator<UpdateScheduleSlotRequest>
{
    public UpdateScheduleSlotRequestValidator()
    {
        RuleFor(x => x.EndTimeUtc)
            .GreaterThan(x => x.StartTimeUtc!.Value)
            .When(x => x.StartTimeUtc.HasValue && x.EndTimeUtc.HasValue)
            .WithMessage("Thời gian kết thúc phải sau thời gian bắt đầu.");
    }
}

public sealed class CreateAppointmentRequestValidator : AbstractValidator<CreateAppointmentRequest>
{
    public CreateAppointmentRequestValidator()
    {
        RuleFor(x => x.ScheduleSlotId)
            .GreaterThan(0)
            .WithMessage("Vui lòng chọn khung giờ khám hợp lệ.");

        RuleFor(x => x.SymptomsNote)
            .MaximumLength(1000)
            .WithMessage("Mô tả triệu chứng tối đa 1000 ký tự.");
    }
}

public sealed class AdminCreateAppointmentRequestValidator : AbstractValidator<AdminCreateAppointmentRequest>
{
    public AdminCreateAppointmentRequestValidator()
    {
        RuleFor(x => x.PatientId)
            .GreaterThan(0)
            .WithMessage("Vui lòng chọn bệnh nhân hợp lệ.");

        RuleFor(x => x.ScheduleSlotId)
            .GreaterThan(0)
            .WithMessage("Vui lòng chọn khung giờ khám hợp lệ.");

        RuleFor(x => x.SymptomsNote)
            .MaximumLength(1000)
            .WithMessage("Mô tả triệu chứng tối đa 1000 ký tự.");
    }
}
