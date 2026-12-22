import { useMemo, useState, type ReactNode } from 'react';
import { useNavigate } from 'react-router-dom';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  Activity,
  AlertCircle,
  CalendarDays,
  CheckCircle2,
  ClipboardEdit,
  Clock,
  RefreshCw,
  Stethoscope,
  Users,
} from 'lucide-react';
import { Badge } from '@/components/Badge';
import { Button } from '@/components/Button';
import { toApiError } from '@/lib/errors';
import {
  medicalRecordsApi,
  type AppointmentStatus,
  type DoctorAppointmentItemDto,
} from '../api/medicalRecordsApi';
import { QrScannerPanel } from '../components/QrScannerPanel';

const STATUS_META: Record<
  AppointmentStatus,
  { label: string; tone: 'sky' | 'teal' | 'emerald' | 'rose' | 'slate' }
> = {
  Confirmed: { label: 'Chờ check-in', tone: 'sky' },
  CheckedIn: { label: 'Đã check-in', tone: 'teal' },
  Completed: { label: 'Đã khám', tone: 'emerald' },
  Cancelled: { label: 'Đã hủy', tone: 'rose' },
  NoShow: { label: 'Vắng mặt', tone: 'slate' },
};

function getTodayDateString(): string {
  const now = new Date();
  const year = now.getFullYear();
  const month = String(now.getMonth() + 1).padStart(2, '0');
  const day = String(now.getDate()).padStart(2, '0');
  return `${year}-${month}-${day}`;
}

function formatTimeRange(startIso: string, endIso: string): string {
  const format = (iso: string) => {
    const date = new Date(iso);
    if (Number.isNaN(date.getTime())) return iso;
    return date.toLocaleTimeString('vi-VN', { hour: '2-digit', minute: '2-digit' });
  };
  return `${format(startIso)} - ${format(endIso)}`;
}

export function DoctorTodayPage() {
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const [selectedDate, setSelectedDate] = useState(getTodayDateString);
  const [actionMessage, setActionMessage] = useState<{
    type: 'success' | 'error';
    text: string;
  } | null>(null);

  const appointmentsQuery = useQuery({
    queryKey: ['doctor-appointments-today', selectedDate],
    queryFn: () => medicalRecordsApi.getDoctorAppointmentsToday(selectedDate),
  });

  const completeMutation = useMutation({
    mutationFn: (appointmentId: number) =>
      medicalRecordsApi.markAppointmentCompleted(appointmentId),
    onSuccess: (updated) => {
      setActionMessage({
        type: 'success',
        text: `Đã đánh dấu hoàn tất buổi khám cho ${updated.patientFullName} (${updated.appointmentCode}).`,
      });
      void queryClient.invalidateQueries({
        queryKey: ['doctor-appointments-today', selectedDate],
      });
    },
    onError: (err) => {
      setActionMessage({ type: 'error', text: toApiError(err).message });
    },
  });

  const items = appointmentsQuery.data ?? [];

  const stats = useMemo(() => {
    const total = items.length;
    const confirmed = items.filter((i) => i.status === 'Confirmed').length;
    const checkedIn = items.filter((i) => i.status === 'CheckedIn').length;
    const completed = items.filter((i) => i.status === 'Completed').length;
    return { total, confirmed, checkedIn, completed };
  }, [items]);

  const handleOpenRecord = (item: DoctorAppointmentItemDto) => {
    navigate(`/doctor/records/${item.appointmentId}`, {
      state: { appointment: item },
    });
  };

  return (
    <div className="space-y-6">
      {/* Page header */}
      <div className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
        <div>
          <h1 className="text-2xl font-bold tracking-tight text-slate-900">Khám bệnh hôm nay</h1>
          <p className="mt-1 text-sm text-slate-500">
            Quét QR check-in bệnh nhân, theo dõi hàng đợi trong ngày và mở hồ sơ khám bệnh.
          </p>
        </div>

        <div className="flex flex-wrap items-center gap-2.5">
          <label className="inline-flex items-center gap-2 rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm text-slate-700 shadow-xs">
            <CalendarDays className="h-4 w-4 text-teal-600" />
            <input
              type="date"
              value={selectedDate}
              onChange={(e) => setSelectedDate(e.target.value)}
              className="bg-transparent text-sm font-medium text-slate-900 focus:outline-none"
            />
          </label>
          <Button
            variant="outline"
            size="md"
            isLoading={appointmentsQuery.isFetching}
            leftIcon={<RefreshCw className="h-4 w-4" />}
            onClick={() => void appointmentsQuery.refetch()}
          >
            Làm mới
          </Button>
        </div>
      </div>

      {/* Stats */}
      <div className="grid grid-cols-2 gap-3 lg:grid-cols-4">
        <StatCard
          label="Tổng lịch hẹn"
          value={stats.total}
          icon={<Users className="h-5 w-5 text-slate-600" />}
          tone="bg-white"
        />
        <StatCard
          label="Chờ check-in"
          value={stats.confirmed}
          icon={<Clock className="h-5 w-5 text-sky-600" />}
          tone="bg-sky-50/50"
        />
        <StatCard
          label="Đã check-in"
          value={stats.checkedIn}
          icon={<Activity className="h-5 w-5 text-teal-600" />}
          tone="bg-teal-50/50"
        />
        <StatCard
          label="Đã hoàn tất"
          value={stats.completed}
          icon={<CheckCircle2 className="h-5 w-5 text-emerald-600" />}
          tone="bg-emerald-50/50"
        />
      </div>

      {/* QR Scanner */}
      <QrScannerPanel
        onCheckedIn={() => {
          void queryClient.invalidateQueries({
            queryKey: ['doctor-appointments-today', selectedDate],
          });
        }}
      />

      {actionMessage ? (
        <div
          className={
            actionMessage.type === 'success'
              ? 'flex items-center gap-2.5 rounded-xl border border-emerald-200 bg-emerald-50 px-4 py-3 text-sm text-emerald-800'
              : 'flex items-center gap-2.5 rounded-xl border border-rose-200 bg-rose-50 px-4 py-3 text-sm text-rose-800'
          }
          role="status"
        >
          {actionMessage.type === 'success' ? (
            <CheckCircle2 className="h-4 w-4 shrink-0 text-emerald-600" />
          ) : (
            <AlertCircle className="h-4 w-4 shrink-0 text-rose-600" />
          )}
          <span>{actionMessage.text}</span>
        </div>
      ) : null}

      {/* Patient Queue Table */}
      <section className="overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-sm">
        <div className="flex items-center justify-between border-b border-slate-200 px-5 py-4">
          <div className="flex items-center gap-2.5">
            <Stethoscope className="h-5 w-5 text-teal-600" />
            <h2 className="text-base font-semibold text-slate-900">
              Danh sách bệnh nhân ngày {selectedDate}
            </h2>
          </div>
          <Badge tone="slate">{items.length} lịch hẹn</Badge>
        </div>

        {appointmentsQuery.isLoading ? (
          <div className="flex items-center justify-center gap-3 py-14 text-sm text-slate-500">
            <div className="h-5 w-5 animate-spin rounded-full border-2 border-teal-600 border-t-transparent" />
            Đang tải danh sách bệnh nhân...
          </div>
        ) : appointmentsQuery.error ? (
          <div className="p-6">
            <div className="flex items-start gap-2.5 rounded-xl border border-rose-200 bg-rose-50 p-4 text-sm text-rose-800">
              <AlertCircle className="mt-0.5 h-5 w-5 shrink-0 text-rose-600" />
              <span>{toApiError(appointmentsQuery.error).message}</span>
            </div>
          </div>
        ) : items.length === 0 ? (
          <div className="px-6 py-14 text-center">
            <CalendarDays className="mx-auto h-10 w-10 text-slate-300" />
            <p className="mt-3 text-sm font-semibold text-slate-700">
              Chưa có lịch hẹn nào trong ngày này
            </p>
            <p className="mt-1 text-xs text-slate-500">
              Chọn ngày khác hoặc kiểm tra lại lịch làm việc đã đăng ký.
            </p>
          </div>
        ) : (
          <div className="overflow-x-auto">
            <table className="min-w-full divide-y divide-slate-200 text-sm">
              <thead className="bg-slate-50 text-left text-xs font-semibold text-slate-600 uppercase">
                <tr>
                  <th className="px-5 py-3">Khung giờ</th>
                  <th className="px-5 py-3">Mã lịch</th>
                  <th className="px-5 py-3">Bệnh nhân</th>
                  <th className="px-5 py-3">Dịch vụ / Triệu chứng</th>
                  <th className="px-5 py-3">Thanh toán</th>
                  <th className="px-5 py-3">Trạng thái</th>
                  <th className="px-5 py-3 text-right">Thao tác</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {items.map((item) => {
                  const statusMeta = STATUS_META[item.status] ?? {
                    label: item.status,
                    tone: 'slate' as const,
                  };
                  const canEditRecord =
                    item.status === 'CheckedIn' || item.status === 'Completed';

                  return (
                    <tr key={item.appointmentId} className="hover:bg-slate-50/70">
                      <td className="px-5 py-3.5 font-medium whitespace-nowrap text-slate-900">
                        {formatTimeRange(item.startTimeUtc, item.endTimeUtc)}
                      </td>
                      <td className="px-5 py-3.5 whitespace-nowrap">
                        <Badge tone="teal">{item.appointmentCode}</Badge>
                      </td>
                      <td className="px-5 py-3.5">
                        <p className="font-semibold text-slate-900">{item.patientFullName}</p>
                        <p className="text-xs text-slate-500">{item.patientPhone || '—'}</p>
                      </td>
                      <td className="max-w-xs px-5 py-3.5">
                        <p className="truncate font-medium text-slate-800">
                          {item.serviceName || 'Khám tổng quát'}
                        </p>
                        <p className="truncate text-xs text-slate-500">
                          {item.symptomsNote || 'Chưa ghi nhận triệu chứng'}
                        </p>
                      </td>
                      <td className="px-5 py-3.5 whitespace-nowrap">
                        <Badge tone={item.paymentStatus === 'Paid' ? 'emerald' : 'amber'}>
                          {item.paymentStatus === 'Paid' ? 'Đã thanh toán' : 'Chưa thanh toán'}
                        </Badge>
                      </td>
                      <td className="px-5 py-3.5 whitespace-nowrap">
                        <Badge tone={statusMeta.tone}>{statusMeta.label}</Badge>
                      </td>
                      <td className="px-5 py-3.5 text-right whitespace-nowrap">
                        <div className="inline-flex items-center gap-2">
                          {canEditRecord ? (
                            <Button
                              size="sm"
                              variant={item.isMedicalRecordFinalized ? 'outline' : 'primary'}
                              leftIcon={<ClipboardEdit className="h-3.5 w-3.5" />}
                              onClick={() => handleOpenRecord(item)}
                            >
                              {item.isMedicalRecordFinalized
                                ? 'Xem hồ sơ'
                                : item.medicalRecordId
                                  ? 'Sửa hồ sơ'
                                  : 'Ghi hồ sơ'}
                            </Button>
                          ) : null}

                          {item.status === 'CheckedIn' ? (
                            <Button
                              size="sm"
                              variant="secondary"
                              isLoading={
                                completeMutation.isPending &&
                                completeMutation.variables === item.appointmentId
                              }
                              leftIcon={<CheckCircle2 className="h-3.5 w-3.5" />}
                              onClick={() => completeMutation.mutate(item.appointmentId)}
                            >
                              Đã khám
                            </Button>
                          ) : null}

                          {item.status === 'Confirmed' ? (
                            <span className="text-xs text-slate-400">Quét QR để mở khám</span>
                          ) : null}
                        </div>
                      </td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>
        )}
      </section>
    </div>
  );
}

function StatCard({
  label,
  value,
  icon,
  tone,
}: {
  label: string;
  value: number;
  icon: ReactNode;
  tone: string;
}) {
  return (
    <div className={`rounded-2xl border border-slate-200 p-4 shadow-xs ${tone}`}>
      <div className="flex items-center justify-between">
        <span className="text-xs font-medium text-slate-500">{label}</span>
        {icon}
      </div>
      <p className="mt-2 text-2xl font-bold text-slate-900">{value}</p>
    </div>
  );
}
