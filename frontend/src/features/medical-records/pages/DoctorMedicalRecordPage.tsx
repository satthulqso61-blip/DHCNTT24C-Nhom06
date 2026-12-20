import { useEffect, useState, type TextareaHTMLAttributes } from 'react';
import { useLocation, useNavigate, useParams } from 'react-router-dom';
import { useFieldArray, useForm } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { useMutation, useQuery } from '@tanstack/react-query';
import {
  AlertCircle,
  ArrowLeft,
  CheckCircle2,
  Lock,
  Pill,
  Plus,
  Save,
  Trash2,
} from 'lucide-react';
import { Badge } from '@/components/Badge';
import { Button } from '@/components/Button';
import { Input } from '@/components/Input';
import { Modal } from '@/components/Modal';
import { toApiError } from '@/lib/errors';
import {
  medicalRecordsApi,
  type DoctorAppointmentItemDto,
  type MedicalRecordDto,
} from '../api/medicalRecordsApi';
import {
  medicalRecordFormSchema,
  type MedicalRecordFormValues,
} from '../schemas/medicalRecordSchemas';

interface LocationState {
  appointment?: DoctorAppointmentItemDto;
}

export function DoctorMedicalRecordPage() {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const location = useLocation();
  const state = (location.state as LocationState | null) ?? null;

  const appointmentId = Number(id);
  const passedAppointment = state?.appointment;

  const [savedRecord, setSavedRecord] = useState<MedicalRecordDto | null>(null);
  const [feedback, setFeedback] = useState<{ type: 'success' | 'error'; text: string } | null>(
    null,
  );
  const [isFinalizeModalOpen, setIsFinalizeModalOpen] = useState(false);

  // If navigated directly without state, check today's list to find medicalRecordId
  const todayLookupQuery = useQuery({
    queryKey: ['doctor-appointment-lookup', appointmentId],
    queryFn: async () => {
      const list = await medicalRecordsApi.getDoctorAppointmentsToday();
      return list.find((item) => item.appointmentId === appointmentId) ?? null;
    },
    enabled: Number.isFinite(appointmentId) && appointmentId > 0 && !passedAppointment,
    retry: false,
  });

  const activeAppointment = passedAppointment ?? todayLookupQuery.data ?? null;
  const knownRecordId = savedRecord?.id ?? activeAppointment?.medicalRecordId ?? null;

  const recordDetailQuery = useQuery({
    queryKey: ['doctor-medical-record', knownRecordId],
    queryFn: () => medicalRecordsApi.getDoctorMedicalRecordDetail(knownRecordId!),
    enabled: Boolean(knownRecordId && knownRecordId > 0),
    retry: false,
  });

  const currentRecord = savedRecord ?? recordDetailQuery.data ?? null;
  const isFinalized = currentRecord?.isFinalized ?? false;

  const form = useForm<MedicalRecordFormValues>({
    resolver: zodResolver(medicalRecordFormSchema),
    defaultValues: {
      chiefComplaint: activeAppointment?.symptomsNote ?? '',
      clinicalFindings: '',
      diagnosisCode: '',
      diagnosisSummary: '',
      treatmentPlan: '',
      doctorNotes: '',
      followUpDate: '',
      prescriptions: [],
    },
  });

  const { fields, append, remove } = useFieldArray({
    control: form.control,
    name: 'prescriptions',
  });

  useEffect(() => {
    if (!currentRecord) return;
    form.reset({
      chiefComplaint: currentRecord.chiefComplaint,
      clinicalFindings: currentRecord.clinicalFindings ?? '',
      diagnosisCode: currentRecord.diagnosisCode ?? '',
      diagnosisSummary: currentRecord.diagnosisSummary,
      treatmentPlan: currentRecord.treatmentPlan,
      doctorNotes: currentRecord.doctorNotes ?? '',
      followUpDate: currentRecord.followUpDate ?? '',
      prescriptions: currentRecord.prescriptions.map((p) => ({
        medicationName: p.medicationName,
        dosage: p.dosage,
        frequency: p.frequency,
        durationDays: p.durationDays,
        instructions: p.instructions ?? '',
      })),
    });
  }, [currentRecord, form]);

  const saveMutation = useMutation({
    mutationFn: async ({
      values,
      finalizeNow,
    }: {
      values: MedicalRecordFormValues;
      finalizeNow: boolean;
    }) => {
      const normalizedPrescriptions = (values.prescriptions ?? []).map((p) => ({
        medicationName: p.medicationName.trim(),
        dosage: p.dosage.trim(),
        frequency: p.frequency.trim(),
        durationDays: Number(p.durationDays),
        instructions: p.instructions?.trim() || null,
      }));

      if (currentRecord && !finalizeNow) {
        return medicalRecordsApi.updateMedicalRecord(currentRecord.id, {
          chiefComplaint: values.chiefComplaint,
          clinicalFindings: values.clinicalFindings?.trim() || null,
          diagnosisCode: values.diagnosisCode?.trim() || null,
          diagnosisSummary: values.diagnosisSummary,
          treatmentPlan: values.treatmentPlan,
          doctorNotes: values.doctorNotes?.trim() || null,
          followUpDate: values.followUpDate?.trim() || null,
          prescriptions: normalizedPrescriptions,
        });
      }

      return medicalRecordsApi.saveMedicalRecord({
        appointmentId,
        chiefComplaint: values.chiefComplaint,
        clinicalFindings: values.clinicalFindings?.trim() || null,
        diagnosisCode: values.diagnosisCode?.trim() || null,
        diagnosisSummary: values.diagnosisSummary,
        treatmentPlan: values.treatmentPlan,
        doctorNotes: values.doctorNotes?.trim() || null,
        followUpDate: values.followUpDate?.trim() || null,
        prescriptions: normalizedPrescriptions,
        finalizeNow,
      });
    },
    onSuccess: (record, variables) => {
      setSavedRecord(record);
      setIsFinalizeModalOpen(false);
      setFeedback({
        type: 'success',
        text: variables.finalizeNow
          ? 'Đã chốt hồ sơ khám và đánh dấu lịch hẹn là Đã khám (Completed).'
          : 'Đã lưu nháp hồ sơ khám thành công.',
      });
    },
    onError: (err) => {
      setIsFinalizeModalOpen(false);
      setFeedback({ type: 'error', text: toApiError(err).message });
    },
  });

  if (!Number.isFinite(appointmentId) || appointmentId <= 0) {
    return (
      <div className="rounded-2xl border border-rose-200 bg-rose-50 p-6 text-rose-800">
        <h1 className="text-lg font-bold">Mã lịch hẹn không hợp lệ</h1>
        <p className="mt-1 text-sm">Vui lòng mở form hồ sơ khám từ trang Khám bệnh hôm nay.</p>
        <Button className="mt-4" variant="outline" onClick={() => navigate('/doctor/today')}>
          Quay lại danh sách
        </Button>
      </div>
    );
  }

  const handleSaveDraft = form.handleSubmit((values) => {
    setFeedback(null);
    saveMutation.mutate({ values, finalizeNow: false });
  });

  const handleOpenFinalizeConfirm = form.handleSubmit(() => {
    setFeedback(null);
    setIsFinalizeModalOpen(true);
  });

  const handleConfirmFinalize = () => {
    const values = form.getValues();
    saveMutation.mutate({ values, finalizeNow: true });
  };

  const { errors } = form.formState;

  return (
    <div className="space-y-6">
      {/* Header */}
      <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
        <div className="flex items-start gap-3">
          <Button
            variant="outline"
            size="sm"
            leftIcon={<ArrowLeft className="h-4 w-4" />}
            onClick={() => navigate('/doctor/today')}
          >
            Quay lại
          </Button>
          <div>
            <div className="flex flex-wrap items-center gap-2">
              <h1 className="text-2xl font-bold tracking-tight text-slate-900">
                Hồ sơ khám bệnh
              </h1>
              <Badge tone="teal">
                {currentRecord?.appointmentCode ??
                  activeAppointment?.appointmentCode ??
                  `#${appointmentId}`}
              </Badge>
              {isFinalized ? (
                <Badge tone="emerald" className="gap-1">
                  <Lock className="h-3 w-3" />
                  Đã chốt
                </Badge>
              ) : (
                <Badge tone="amber">Bản nháp</Badge>
              )}
            </div>
            <p className="mt-1 text-sm text-slate-500">
              Bệnh nhân:{' '}
              <strong className="text-slate-800">
                {currentRecord?.patientFullName ?? activeAppointment?.patientFullName ?? '—'}
              </strong>{' '}
              · Ngày khám:{' '}
              <strong className="text-slate-800">
                {currentRecord?.appointmentDate ?? activeAppointment?.appointmentDate ?? '—'}
              </strong>
            </p>
          </div>
        </div>
      </div>

      {isFinalized ? (
        <div className="flex items-center gap-2.5 rounded-xl border border-emerald-200 bg-emerald-50 px-4 py-3 text-sm text-emerald-900">
          <Lock className="h-4 w-4 shrink-0 text-emerald-600" />
          <span>
            Hồ sơ khám này đã được chốt nên đang ở chế độ <strong>chỉ đọc</strong>. Bệnh nhân hiện
            có thể xem kết quả khám trong trang Lịch hẹn của tôi.
          </span>
        </div>
      ) : null}

      {feedback ? (
        <div
          className={
            feedback.type === 'success'
              ? 'flex items-center gap-2.5 rounded-xl border border-emerald-200 bg-emerald-50 px-4 py-3 text-sm text-emerald-800'
              : 'flex items-center gap-2.5 rounded-xl border border-rose-200 bg-rose-50 px-4 py-3 text-sm text-rose-800'
          }
          role="status"
        >
          {feedback.type === 'success' ? (
            <CheckCircle2 className="h-4 w-4 shrink-0 text-emerald-600" />
          ) : (
            <AlertCircle className="h-4 w-4 shrink-0 text-rose-600" />
          )}
          <span>{feedback.text}</span>
        </div>
      ) : null}

      {recordDetailQuery.isLoading ? (
        <div className="flex items-center justify-center gap-3 rounded-2xl border border-slate-200 bg-white py-14 text-sm text-slate-500">
          <div className="h-5 w-5 animate-spin rounded-full border-2 border-teal-600 border-t-transparent" />
          Đang tải hồ sơ khám hiện có...
        </div>
      ) : (
        <form onSubmit={handleSaveDraft} className="space-y-6">
          {/* Clinical section */}
          <section className="space-y-4 rounded-2xl border border-slate-200 bg-white p-6 shadow-sm">
            <h2 className="text-base font-semibold text-slate-900">Thông tin khám lâm sàng</h2>

            <div className="grid gap-4 sm:grid-cols-2">
              <div className="sm:col-span-2">
                <TextareaField
                  label="Lý do khám / Triệu chứng chính"
                  required
                  disabled={isFinalized}
                  placeholder="Ví dụ: Đau đầu, sốt nhẹ 2 ngày, ho khan..."
                  error={errors.chiefComplaint?.message}
                  {...form.register('chiefComplaint')}
                />
              </div>

              <div className="sm:col-span-2">
                <TextareaField
                  label="Khám lâm sàng"
                  disabled={isFinalized}
                  placeholder="Ví dụ: Nhiệt độ 38.2°C, họng đỏ nhẹ, phổi thông khí đều..."
                  error={errors.clinicalFindings?.message}
                  {...form.register('clinicalFindings')}
                />
              </div>

              <Input
                label="Mã chẩn đoán (ICD-10)"
                disabled={isFinalized}
                placeholder="Ví dụ: J00"
                error={errors.diagnosisCode?.message}
                {...form.register('diagnosisCode')}
              />

              <Input
                label="Ngày tái khám đề xuất"
                type="date"
                disabled={isFinalized}
                error={errors.followUpDate?.message}
                {...form.register('followUpDate')}
              />

              <div className="sm:col-span-2">
                <TextareaField
                  label="Chẩn đoán"
                  required
                  disabled={isFinalized}
                  placeholder="Ví dụ: Viêm mũi họng cấp tính"
                  error={errors.diagnosisSummary?.message}
                  {...form.register('diagnosisSummary')}
                />
              </div>

              <div className="sm:col-span-2">
                <TextareaField
                  label="Hướng điều trị / Lời dặn"
                  required
                  disabled={isFinalized}
                  placeholder="Ví dụ: Nghỉ ngơi, uống đủ nước, tái khám nếu sốt cao trên 39°C..."
                  error={errors.treatmentPlan?.message}
                  {...form.register('treatmentPlan')}
                />
              </div>

              <div className="sm:col-span-2">
                <TextareaField
                  label="Ghi chú nội bộ của bác sĩ"
                  disabled={isFinalized}
                  placeholder="Ghi chú thêm (nếu có)"
                  error={errors.doctorNotes?.message}
                  {...form.register('doctorNotes')}
                />
              </div>
            </div>
          </section>

          {/* Prescriptions section */}
          <section className="space-y-4 rounded-2xl border border-slate-200 bg-white p-6 shadow-sm">
            <div className="flex flex-wrap items-center justify-between gap-2">
              <div className="flex items-center gap-2">
                <Pill className="h-5 w-5 text-teal-600" />
                <h2 className="text-base font-semibold text-slate-900">Đơn thuốc</h2>
              </div>
              {!isFinalized ? (
                <Button
                  size="sm"
                  variant="outline"
                  leftIcon={<Plus className="h-4 w-4" />}
                  onClick={() =>
                    append({
                      medicationName: '',
                      dosage: '',
                      frequency: '',
                      durationDays: 3,
                      instructions: '',
                    })
                  }
                >
                  Thêm thuốc
                </Button>
              ) : null}
            </div>

            {fields.length === 0 ? (
              <p className="rounded-xl border border-dashed border-slate-200 bg-slate-50 px-4 py-4 text-sm text-slate-500">
                Chưa có thuốc nào trong đơn. Nhấn &ldquo;Thêm thuốc&rdquo; nếu cần kê đơn.
              </p>
            ) : (
              <div className="space-y-3">
                {fields.map((field, index) => (
                  <div
                    key={field.id}
                    className="grid gap-3 rounded-xl border border-slate-200 bg-slate-50/60 p-4 sm:grid-cols-12"
                  >
                    <div className="sm:col-span-4">
                      <Input
                        label="Tên thuốc"
                        required
                        disabled={isFinalized}
                        placeholder="Paracetamol"
                        error={errors.prescriptions?.[index]?.medicationName?.message}
                        {...form.register(`prescriptions.${index}.medicationName`)}
                      />
                    </div>
                    <div className="sm:col-span-2">
                      <Input
                        label="Liều dùng"
                        required
                        disabled={isFinalized}
                        placeholder="500mg"
                        error={errors.prescriptions?.[index]?.dosage?.message}
                        {...form.register(`prescriptions.${index}.dosage`)}
                      />
                    </div>
                    <div className="sm:col-span-3">
                      <Input
                        label="Tần suất"
                        required
                        disabled={isFinalized}
                        placeholder="3 lần/ngày"
                        error={errors.prescriptions?.[index]?.frequency?.message}
                        {...form.register(`prescriptions.${index}.frequency`)}
                      />
                    </div>
                    <div className="sm:col-span-2">
                      <Input
                        label="Số ngày"
                        type="number"
                        min={1}
                        max={365}
                        required
                        disabled={isFinalized}
                        error={errors.prescriptions?.[index]?.durationDays?.message}
                        {...form.register(`prescriptions.${index}.durationDays`, {
                          valueAsNumber: true,
                        })}
                      />
                    </div>
                    <div className="flex items-end justify-end sm:col-span-1">
                      {!isFinalized ? (
                        <button
                          type="button"
                          onClick={() => remove(index)}
                          aria-label="Xóa thuốc"
                          className="cursor-pointer rounded-lg p-2 text-rose-500 hover:bg-rose-50 hover:text-rose-700"
                        >
                          <Trash2 className="h-4 w-4" />
                        </button>
                      ) : null}
                    </div>
                    <div className="sm:col-span-12">
                      <Input
                        label="Hướng dẫn sử dụng"
                        disabled={isFinalized}
                        placeholder="Uống sau ăn"
                        error={errors.prescriptions?.[index]?.instructions?.message}
                        {...form.register(`prescriptions.${index}.instructions`)}
                      />
                    </div>
                  </div>
                ))}
              </div>
            )}
          </section>

          {/* Footer actions */}
          {!isFinalized ? (
            <div className="flex flex-wrap items-center justify-end gap-3">
              <Button variant="outline" onClick={() => navigate('/doctor/today')}>
                Hủy
              </Button>
              <Button
                type="submit"
                variant="secondary"
                isLoading={saveMutation.isPending}
                leftIcon={<Save className="h-4 w-4" />}
              >
                Lưu nháp
              </Button>
              <Button
                variant="primary"
                isLoading={saveMutation.isPending}
                leftIcon={<CheckCircle2 className="h-4 w-4" />}
                onClick={() => void handleOpenFinalizeConfirm()}
              >
                Chốt hồ sơ &amp; Đánh dấu đã khám
              </Button>
            </div>
          ) : null}
        </form>
      )}

      <Modal
        isOpen={isFinalizeModalOpen}
        onClose={() => setIsFinalizeModalOpen(false)}
        title="Xác nhận chốt hồ sơ khám"
        subtitle="Sau khi chốt, hồ sơ khám sẽ khóa chỉnh sửa và lịch hẹn tự động chuyển sang Đã khám."
      >
        <div className="space-y-4">
          <p className="text-sm text-slate-600">
            Bạn có chắc chắn muốn chốt kết quả khám và đơn thuốc hiện tại? Bệnh nhân sẽ có thể xem
            hồ sơ này ngay sau khi xác nhận.
          </p>
          <div className="flex justify-end gap-2">
            <Button variant="outline" onClick={() => setIsFinalizeModalOpen(false)}>
              Xem lại
            </Button>
            <Button
              isLoading={saveMutation.isPending}
              leftIcon={<Lock className="h-4 w-4" />}
              onClick={handleConfirmFinalize}
            >
              Xác nhận chốt hồ sơ
            </Button>
          </div>
        </div>
      </Modal>
    </div>
  );
}

interface TextareaFieldProps extends TextareaHTMLAttributes<HTMLTextAreaElement> {
  label: string;
  error?: string;
}

function TextareaField({ label, error, required, ...props }: TextareaFieldProps) {
  return (
    <div className="space-y-1.5">
      <label className="block text-sm font-medium text-slate-700">
        {label}
        {required ? <span className="ml-1 text-rose-500">*</span> : null}
      </label>
      <textarea
        rows={3}
        className={`block w-full rounded-lg border bg-white px-3.5 py-2 text-sm text-slate-900 placeholder:text-slate-400 transition-colors focus:ring-2 focus:outline-none disabled:cursor-not-allowed disabled:bg-slate-100 disabled:text-slate-500 ${
          error
            ? 'border-rose-500 focus:border-rose-500 focus:ring-rose-200'
            : 'border-slate-300 focus:border-teal-600 focus:ring-teal-100'
        }`}
        {...props}
      />
      {error ? (
        <p className="text-xs font-medium text-rose-600" role="alert">
          {error}
        </p>
      ) : null}
    </div>
  );
}
