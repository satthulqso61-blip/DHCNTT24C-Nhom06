import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useNavigate } from 'react-router-dom';
import {
  AlertTriangle,
  CalendarPlus,
  ClipboardList,
  FileHeart,
  QrCode,
  XCircle,
} from 'lucide-react';
import { Badge } from '@/components/Badge';
import { Button } from '@/components/Button';
import { Modal } from '@/components/Modal';
import type { AppointmentStatus, PaymentStatus } from '@/features/medical-records/api/medicalRecordsApi';
import { PatientMedicalRecordModal } from '@/features/medical-records/components/PatientMedicalRecordModal';
import { QrTicketModal } from '@/features/medical-records/components/QrTicketModal';
import { toApiError } from '@/lib/errors';
import {
  schedulingApi,
  schedulingQueryKeys,
  type AppointmentDto,
} from '../api/schedulingApi';

const STATUS_BADGE: Record<
  AppointmentStatus,
  { label: string; tone: 'teal' | 'sky' | 'emerald' | 'rose' | 'amber' | 'slate' }
> = {
  Confirmed: { label: 'Đã xác nhận', tone: 'teal' },
  CheckedIn: { label: 'Đã check-in', tone: 'sky' },
  Completed: { label: 'Đã hoàn thành', tone: 'emerald' },
  Cancelled: { label: 'Đã hủy', tone: 'rose' },
  NoShow: { label: 'Vắng mặt', tone: 'amber' },
};

const PAYMENT_BADGE: Record<PaymentStatus, { label: string; tone: 'emerald' | 'amber' | 'slate' }> = {
  Paid: { label: 'Đã thanh toán', tone: 'emerald' },
  Unpaid: { label: 'Chưa thanh toán', tone: 'amber' },
  Refunded: { label: 'Đã hoàn tiền', tone: 'slate' },
};

function formatTimeRange(startIso: string, endIso: string): string {
  const fmt = (iso: string) =>
    new Date(iso).toLocaleTimeString('vi-VN', {
      hour: '2-digit',
      minute: '2-digit',
    });
  return `${fmt(startIso)} - ${fmt(endIso)}`;
}

export function MyAppointmentsPage() {
  const navigate = useNavigate();
  const queryClient = useQueryClient();

  const [tab, setTab] = useState<'upcoming' | 'history'>('upcoming');
  const [page, setPage] = useState(1);
  const [qrAppointmentId, setQrAppointmentId] = useState<number | null>(null);
  const [recordModalTarget, setRecordModalTarget] = useState<{
    appointmentId: number;
    medicalRecordId: number | null;
  } | null>(null);
  const [cancelTarget, setCancelTarget] = useState<AppointmentDto | null>(null);
  const [cancelReason, setCancelReason] = useState('');
  const [cancelFeedback, setCancelFeedback] = useState<string | null>(null);

  const bookingStatusQuery = useQuery({
    queryKey: schedulingQueryKeys.myBookingStatus(),
    queryFn: schedulingApi.getMyBookingStatus,
  });

  const appointmentsQuery = useQuery({
    queryKey: schedulingQueryKeys.myAppointments(tab, page),
    queryFn: () => schedulingApi.getMyAppointments(tab, page, 20),
  });

  const cancelMutation = useMutation({
    mutationFn: ({ appointmentId, reason }: { appointmentId: number; reason?: string }) =>
      schedulingApi.cancelMyAppointment(appointmentId, reason),
    onSuccess: (res) => {
      setCancelTarget(null);
      setCancelReason('');
      if (res.isLateCancel) {
        setCancelFeedback(
          res.bookingLockedUntilUtc
            ? `Đã hủy lịch ${res.appointmentCode}. Do hủy sát giờ (${res.lateCancelCount} lần), tài khoản tạm khóa đặt lịch đến ${new Date(res.bookingLockedUntilUtc).toLocaleString('vi-VN')}.`
            : `Đã hủy lịch ${res.appointmentCode}. Lưu ý: đây là lần hủy sát giờ thứ ${res.lateCancelCount}/3 trong 30 ngày.`,
        );
      } else {
        setCancelFeedback(`Đã hủy lịch hẹn ${res.appointmentCode} thành công.`);
      }
      void queryClient.invalidateQueries({ queryKey: schedulingQueryKeys.all });
    },
  });

  const items = appointmentsQuery.data?.items ?? [];

  return (
    <div className="space-y-6">
      <header className="flex flex-col justify-between gap-4 rounded-2xl border border-slate-200 bg-white p-6 shadow-sm sm:flex-row sm:items-center">
        <div>
          <div className="flex items-center gap-2 text-teal-700">
            <ClipboardList className="h-5 w-5" />
            <span className="text-xs font-semibold uppercase tracking-wider">Vai trò 3 · Bệnh nhân</span>
          </div>
          <h1 className="mt-1 text-2xl font-bold text-slate-900">Lịch hẹn của tôi</h1>
          <p className="mt-1 text-sm text-slate-500">
            Theo dõi lịch khám sắp tới, mở phiếu QR check-in, hủy lịch hoặc xem lại hồ sơ khám bệnh.
          </p>
        </div>
        <Button leftIcon={<CalendarPlus className="h-4 w-4" />} onClick={() => navigate('/appointments/book')}>
          Đặt lịch mới
        </Button>
      </header>

      {bookingStatusQuery.data && bookingStatusQuery.data.lateCancelCount > 0 ? (
        <div
          className={`flex items-start gap-3 rounded-2xl border p-4 text-sm ${
            bookingStatusQuery.data.isBookingLocked
              ? 'border-rose-200 bg-rose-50 text-rose-900'
              : 'border-amber-200 bg-amber-50 text-amber-900'
          }`}
        >
          <AlertTriangle className="mt-0.5 h-5 w-5 shrink-0" />
          <div>
            <span className="font-semibold">
              Số lần hủy sát giờ (dưới 2 giờ): {bookingStatusQuery.data.lateCancelCount}/3
            </span>
            {bookingStatusQuery.data.isBookingLocked && bookingStatusQuery.data.bookingLockedUntilUtc ? (
              <p className="mt-0.5">
                Tài khoản đang bị tạm khóa đặt lịch mới đến{' '}
                <strong>{new Date(bookingStatusQuery.data.bookingLockedUntilUtc).toLocaleString('vi-VN')}</strong>.
              </p>
            ) : null}
          </div>
        </div>
      ) : null}

      {cancelFeedback ? (
        <div className="rounded-2xl border border-teal-200 bg-teal-50 px-4 py-3 text-sm text-teal-900">
          {cancelFeedback}
        </div>
      ) : null}

      <div className="flex gap-2 border-b border-slate-200">
        <button
          type="button"
          onClick={() => {
            setTab('upcoming');
            setPage(1);
          }}
          className={`border-b-2 px-4 py-2.5 text-sm font-semibold transition ${
            tab === 'upcoming'
              ? 'border-teal-600 text-teal-700'
              : 'border-transparent text-slate-500 hover:text-slate-800'
          }`}
        >
          Sắp tới
        </button>
        <button
          type="button"
          onClick={() => {
            setTab('history');
            setPage(1);
          }}
          className={`border-b-2 px-4 py-2.5 text-sm font-semibold transition ${
            tab === 'history'
              ? 'border-teal-600 text-teal-700'
              : 'border-transparent text-slate-500 hover:text-slate-800'
          }`}
        >
          Lịch sử đã khám / đã hủy
        </button>
      </div>

      {appointmentsQuery.isLoading ? (
        <div className="rounded-2xl border border-slate-200 bg-white p-10 text-center text-sm text-slate-500">
          Đang tải danh sách lịch hẹn...
        </div>
      ) : items.length === 0 ? (
        <div className="rounded-2xl border border-dashed border-slate-300 bg-white p-10 text-center">
          <p className="text-sm text-slate-500">
            {tab === 'upcoming'
              ? 'Bạn chưa có lịch hẹn sắp tới nào.'
              : 'Chưa có lịch sử khám bệnh hoặc lịch đã hủy.'}
          </p>
          {tab === 'upcoming' ? (
            <Button className="mt-4" size="sm" onClick={() => navigate('/appointments/book')}>
              Đặt lịch khám ngay
            </Button>
          ) : null}
        </div>
      ) : (
        <div className="space-y-4">
          {items.map((apt) => {
            const st = STATUS_BADGE[apt.status];
            const pm = PAYMENT_BADGE[apt.paymentStatus];
            return (
              <article
                key={apt.id}
                className="flex flex-col justify-between gap-4 rounded-2xl border border-slate-200 bg-white p-5 shadow-sm md:flex-row md:items-center"
              >
                <div className="space-y-1.5">
                  <div className="flex flex-wrap items-center gap-2">
                    <span className="font-mono text-xs font-bold text-slate-600">{apt.appointmentCode}</span>
                    <Badge tone={st.tone}>{st.label}</Badge>
                    <Badge tone={pm.tone}>{pm.label}</Badge>
                  </div>
                  <h3 className="text-base font-bold text-slate-900">
                    Bác sĩ: {apt.doctorFullName}
                    {apt.serviceName ? ` · ${apt.serviceName}` : ''}
                  </h3>
                  <p className="text-sm text-slate-600">
                    Ngày <strong>{apt.appointmentDate}</strong> · Khung giờ{' '}
                    <strong>{formatTimeRange(apt.startTimeUtc, apt.endTimeUtc)}</strong>
                  </p>
                  {apt.symptomsNote ? (
                    <p className="text-xs text-slate-500">Triệu chứng: {apt.symptomsNote}</p>
                  ) : null}
                  {apt.cancelReason ? (
                    <p className="text-xs text-rose-600">Lý do hủy: {apt.cancelReason}</p>
                  ) : null}
                </div>

                <div className="flex flex-wrap gap-2">
                  {apt.status === 'Confirmed' ? (
                    <>
                      <Button
                        size="sm"
                        leftIcon={<QrCode className="h-4 w-4" />}
                        onClick={() => setQrAppointmentId(apt.id)}
                      >
                        Phiếu QR
                      </Button>
                      <Button
                        size="sm"
                        variant="outline"
                        leftIcon={<XCircle className="h-4 w-4" />}
                        onClick={() => setCancelTarget(apt)}
                      >
                        Hủy lịch
                      </Button>
                    </>
                  ) : null}

                  {apt.status === 'Completed' || apt.medicalRecordId ? (
                    <Button
                      size="sm"
                      variant="outline"
                      leftIcon={<FileHeart className="h-4 w-4" />}
                      onClick={() =>
                        setRecordModalTarget({
                          appointmentId: apt.id,
                          medicalRecordId: apt.medicalRecordId,
                        })
                      }
                    >
                      Xem hồ sơ khám
                    </Button>
                  ) : null}
                </div>
              </article>
            );
          })}
        </div>
      )}

      {/* Modal hủy lịch */}
      <Modal
        isOpen={Boolean(cancelTarget)}
        onClose={() => {
          setCancelTarget(null);
          setCancelReason('');
        }}
        title="Xác nhận hủy lịch hẹn"
      >
        {cancelTarget ? (
          <div className="space-y-4">
            <p className="text-sm text-slate-700">
              Bạn có chắc chắn muốn hủy lịch hẹn <strong>{cancelTarget.appointmentCode}</strong> với bác sĩ{' '}
              <strong>{cancelTarget.doctorFullName}</strong> vào ngày {cancelTarget.appointmentDate}?
            </p>

            {cancelTarget.isLateCancelWindow ? (
              <div className="rounded-xl border border-rose-200 bg-rose-50 p-3.5 text-sm text-rose-800">
                <strong>Cảnh báo hủy muộn:</strong> Hiện tại còn dưới 2 giờ trước giờ khám. Nếu hủy lúc này, hệ thống sẽ tính 1 lần hủy muộn (đạt 3 lần trong 30 ngày sẽ bị khóa đặt lịch 7 ngày).
              </div>
            ) : null}

            <div>
              <label htmlFor="cancel-reason" className="mb-1 block text-sm font-medium text-slate-700">
                Lý do hủy (tùy chọn)
              </label>
              <textarea
                id="cancel-reason"
                rows={2}
                value={cancelReason}
                onChange={(e) => setCancelReason(e.target.value)}
                placeholder="Ví dụ: Bận công việc đột xuất..."
                className="w-full rounded-xl border border-slate-300 px-3 py-2 text-sm outline-none focus:border-teal-600"
              />
            </div>

            {cancelMutation.isError ? (
              <p className="text-sm text-rose-600">{toApiError(cancelMutation.error).message}</p>
            ) : null}

            <div className="flex justify-end gap-2">
              <Button variant="outline" onClick={() => setCancelTarget(null)}>
                Giữ lại lịch
              </Button>
              <Button
                variant="danger"
                isLoading={cancelMutation.isPending}
                onClick={() =>
                  cancelMutation.mutate({
                    appointmentId: cancelTarget.id,
                    reason: cancelReason,
                  })
                }
              >
                Xác nhận hủy lịch
              </Button>
            </div>
          </div>
        ) : null}
      </Modal>

      {qrAppointmentId ? (
        <QrTicketModal
          appointmentId={qrAppointmentId}
          isOpen={Boolean(qrAppointmentId)}
          onClose={() => setQrAppointmentId(null)}
        />
      ) : null}

      {recordModalTarget ? (
        <PatientMedicalRecordModal
          appointmentId={recordModalTarget.appointmentId}
          medicalRecordId={recordModalTarget.medicalRecordId}
          isOpen={Boolean(recordModalTarget)}
          onClose={() => setRecordModalTarget(null)}
        />
      ) : null}
    </div>
  );
}
