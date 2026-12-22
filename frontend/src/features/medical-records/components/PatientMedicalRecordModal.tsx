import { useQuery } from '@tanstack/react-query';
import { AlertCircle, CalendarDays, FileText, Pill, Stethoscope } from 'lucide-react';
import { Badge } from '@/components/Badge';
import { Button } from '@/components/Button';
import { Modal } from '@/components/Modal';
import { toApiError } from '@/lib/errors';
import { medicalRecordsApi, type MedicalRecordDto } from '../api/medicalRecordsApi';

export interface PatientMedicalRecordModalProps {
  /** ID của lịch hẹn cần xem hồ sơ khám */
  appointmentId: number;
  /** ID hồ sơ khám (tùy chọn, nếu truyền sẽ gọi thẳng API chi tiết để nhanh hơn) */
  medicalRecordId?: number | null;
  isOpen: boolean;
  onClose: () => void;
}

function formatDate(dateStr: string | null): string {
  if (!dateStr) return '—';
  const parts = dateStr.split('-');
  if (parts.length !== 3) return dateStr;
  return `${parts[2]}/${parts[1]}/${parts[0]}`;
}

function formatDateTime(iso: string | null): string {
  if (!iso) return '—';
  const date = new Date(iso);
  if (Number.isNaN(date.getTime())) return iso;
  return date.toLocaleString('vi-VN', {
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
  });
}

export function PatientMedicalRecordModal({
  appointmentId,
  medicalRecordId,
  isOpen,
  onClose,
}: PatientMedicalRecordModalProps) {
  const recordQuery = useQuery<MedicalRecordDto | null>({
    queryKey: ['patient-medical-record', appointmentId, medicalRecordId ?? null],
    queryFn: async () => {
      if (medicalRecordId && medicalRecordId > 0) {
        return medicalRecordsApi.getMyMedicalRecordDetail(medicalRecordId);
      }

      const paged = await medicalRecordsApi.getMyMedicalRecords(1, 100);
      const matched = paged.items.find((item) => item.appointmentId === appointmentId);
      if (!matched) {
        return null;
      }

      return medicalRecordsApi.getMyMedicalRecordDetail(matched.id);
    },
    enabled: isOpen && (appointmentId > 0 || (medicalRecordId ?? 0) > 0),
    retry: false,
  });

  const record = recordQuery.data;

  return (
    <Modal
      isOpen={isOpen}
      onClose={onClose}
      title="Chi tiết hồ sơ khám bệnh"
      subtitle="Kết quả khám, chẩn đoán và đơn thuốc đã được bác sĩ chốt."
    >
      {recordQuery.isLoading ? (
        <div className="flex flex-col items-center justify-center gap-3 py-10">
          <div className="h-8 w-8 animate-spin rounded-full border-2 border-teal-600 border-t-transparent" />
          <p className="text-sm text-slate-600">Đang tải hồ sơ khám...</p>
        </div>
      ) : recordQuery.error ? (
        <div className="space-y-4">
          <div className="flex items-start gap-3 rounded-xl border border-rose-200 bg-rose-50 p-4 text-rose-800">
            <AlertCircle className="mt-0.5 h-5 w-5 shrink-0 text-rose-600" />
            <div className="text-sm">
              <p className="font-semibold">Không thể tải hồ sơ khám</p>
              <p className="mt-1">{toApiError(recordQuery.error).message}</p>
            </div>
          </div>
          <div className="flex justify-end gap-2">
            <Button variant="outline" onClick={onClose}>
              Đóng
            </Button>
            <Button onClick={() => void recordQuery.refetch()}>Thử lại</Button>
          </div>
        </div>
      ) : !record ? (
        <div className="space-y-4 py-6 text-center">
          <div className="mx-auto flex h-12 w-12 items-center justify-center rounded-full bg-slate-100 text-slate-500">
            <FileText className="h-6 w-6" />
          </div>
          <div>
            <p className="font-semibold text-slate-900">Chưa có hồ sơ khám được chốt</p>
            <p className="mt-1 text-sm text-slate-500">
              Hồ sơ khám sẽ hiển thị tại đây sau khi bác sĩ hoàn tất khám và chốt kết quả.
            </p>
          </div>
          <div className="flex justify-center">
            <Button variant="outline" onClick={onClose}>
              Đóng
            </Button>
          </div>
        </div>
      ) : (
        <div className="space-y-5">
          {/* Header summary */}
          <div className="rounded-xl border border-slate-200 bg-slate-50 p-4">
            <div className="flex flex-wrap items-center justify-between gap-2">
              <div className="flex flex-wrap items-center gap-2">
                <Badge tone="teal">{record.appointmentCode}</Badge>
                {record.diagnosisCode ? <Badge tone="sky">ICD: {record.diagnosisCode}</Badge> : null}
                <Badge tone="emerald">Đã chốt hồ sơ</Badge>
              </div>
              <span className="inline-flex items-center gap-1.5 text-xs text-slate-500">
                <CalendarDays className="h-3.5 w-3.5" />
                {formatDate(record.appointmentDate)}
              </span>
            </div>

            <div className="mt-3 grid gap-2 text-sm sm:grid-cols-2">
              <div className="flex items-center gap-2 text-slate-700">
                <Stethoscope className="h-4 w-4 text-teal-600" />
                <span>
                  Bác sĩ: <strong className="text-slate-900">{record.doctorFullName || '—'}</strong>
                </span>
              </div>
              <div className="text-slate-700">
                Chốt lúc:{' '}
                <strong className="text-slate-900">{formatDateTime(record.finalizedAtUtc)}</strong>
              </div>
            </div>
          </div>

          {/* Clinical fields */}
          <div className="space-y-3">
            <DetailSection label="Lý do khám / Triệu chứng chính" content={record.chiefComplaint} />
            {record.clinicalFindings ? (
              <DetailSection label="Khám lâm sàng" content={record.clinicalFindings} />
            ) : null}
            <DetailSection label="Chẩn đoán" content={record.diagnosisSummary} highlight />
            <DetailSection label="Hướng điều trị / Lời dặn" content={record.treatmentPlan} />
            {record.doctorNotes ? (
              <DetailSection label="Ghi chú của bác sĩ" content={record.doctorNotes} />
            ) : null}
            {record.followUpDate ? (
              <div className="rounded-xl border border-amber-200 bg-amber-50 px-4 py-3 text-sm text-amber-900">
                <strong>Ngày tái khám đề xuất:</strong> {formatDate(record.followUpDate)}
              </div>
            ) : null}
          </div>

          {/* Prescriptions */}
          <div className="space-y-2.5">
            <h3 className="flex items-center gap-2 text-sm font-semibold text-slate-900">
              <Pill className="h-4 w-4 text-teal-600" />
              Đơn thuốc ({record.prescriptions.length})
            </h3>
            {record.prescriptions.length === 0 ? (
              <p className="rounded-xl border border-dashed border-slate-200 bg-slate-50 px-4 py-3 text-sm text-slate-500">
                Không có đơn thuốc kèm theo.
              </p>
            ) : (
              <div className="overflow-x-auto rounded-xl border border-slate-200">
                <table className="min-w-full divide-y divide-slate-200 text-sm">
                  <thead className="bg-slate-50 text-left text-xs font-semibold text-slate-600">
                    <tr>
                      <th className="px-3.5 py-2.5">Tên thuốc</th>
                      <th className="px-3.5 py-2.5">Liều dùng</th>
                      <th className="px-3.5 py-2.5">Tần suất</th>
                      <th className="px-3.5 py-2.5">Số ngày</th>
                      <th className="px-3.5 py-2.5">Hướng dẫn</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-100 bg-white">
                    {record.prescriptions.map((item) => (
                      <tr key={item.id}>
                        <td className="px-3.5 py-2.5 font-medium text-slate-900">
                          {item.medicationName}
                        </td>
                        <td className="px-3.5 py-2.5 text-slate-700">{item.dosage}</td>
                        <td className="px-3.5 py-2.5 text-slate-700">{item.frequency}</td>
                        <td className="px-3.5 py-2.5 text-slate-700">{item.durationDays} ngày</td>
                        <td className="px-3.5 py-2.5 text-slate-600">
                          {item.instructions || '—'}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </div>

          <div className="flex justify-end pt-1">
            <Button onClick={onClose}>Đóng</Button>
          </div>
        </div>
      )}
    </Modal>
  );
}

function DetailSection({
  label,
  content,
  highlight = false,
}: {
  label: string;
  content: string;
  highlight?: boolean;
}) {
  return (
    <div
      className={
        highlight
          ? 'rounded-xl border border-teal-200 bg-teal-50/60 p-3.5'
          : 'rounded-xl border border-slate-200 bg-white p-3.5'
      }
    >
      <p className="text-xs font-semibold text-slate-500">{label}</p>
      <p className="mt-1 whitespace-pre-line text-sm text-slate-900">{content}</p>
    </div>
  );
}
