import { useEffect, useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useNavigate, useSearchParams } from 'react-router-dom';
import {
  AlertTriangle,
  CalendarCheck,
  CheckCircle2,
  Clock,
  Lock,
  Search,
  Stethoscope,
} from 'lucide-react';
import { Badge } from '@/components/Badge';
import { Button } from '@/components/Button';
import { QrTicketModal } from '@/features/medical-records/components/QrTicketModal';
import { toApiError } from '@/lib/errors';
import {
  schedulingApi,
  schedulingQueryKeys,
  type AppointmentDto,
  type PublicDoctorDto,
} from '../api/schedulingApi';

function getTodayDateString(): string {
  const now = new Date();
  const offsetMs = now.getTimezoneOffset() * 60_000;
  return new Date(now.getTime() - offsetMs).toISOString().slice(0, 10);
}

function getTomorrowDateString(): string {
  const now = new Date(Date.now() + 86_400_000);
  const offsetMs = now.getTimezoneOffset() * 60_000;
  return new Date(now.getTime() - offsetMs).toISOString().slice(0, 10);
}

function formatTimeRange(startIso: string, endIso: string): string {
  const fmt = (iso: string) =>
    new Date(iso).toLocaleTimeString('vi-VN', {
      hour: '2-digit',
      minute: '2-digit',
    });
  return `${fmt(startIso)} - ${fmt(endIso)}`;
}

function formatDateTime(iso: string | null): string {
  if (!iso) return '';
  return new Date(iso).toLocaleString('vi-VN', {
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
  });
}

export function BookAppointmentPage() {
  const [searchParams] = useSearchParams();
  const navigate = useNavigate();
  const queryClient = useQueryClient();

  const initialDoctorId = Number(searchParams.get('doctorId')) || null;

  const [doctorSearch, setDoctorSearch] = useState('');
  const [selectedDoctorId, setSelectedDoctorId] = useState<number | null>(initialDoctorId);
  const [selectedDate, setSelectedDate] = useState<string>(getTomorrowDateString());
  const [selectedSlotId, setSelectedSlotId] = useState<number | null>(null);
  const [selectedServiceId, setSelectedServiceId] = useState<number | ''>('');
  const [symptomsNote, setSymptomsNote] = useState('');
  const [bookedAppointment, setBookedAppointment] = useState<AppointmentDto | null>(null);
  const [qrModalAppointmentId, setQrModalAppointmentId] = useState<number | null>(null);

  const bookingStatusQuery = useQuery({
    queryKey: schedulingQueryKeys.myBookingStatus(),
    queryFn: schedulingApi.getMyBookingStatus,
  });

  const doctorsQuery = useQuery({
    queryKey: schedulingQueryKeys.doctors(doctorSearch),
    queryFn: () => schedulingApi.getPublicDoctors(doctorSearch),
  });

  const selectedDoctor: PublicDoctorDto | null = useMemo(() => {
    const list = doctorsQuery.data ?? [];
    if (selectedDoctorId) {
      return list.find((d) => d.id === selectedDoctorId) ?? null;
    }
    return list[0] ?? null;
  }, [doctorsQuery.data, selectedDoctorId]);

  useEffect(() => {
    const firstDoctor = doctorsQuery.data?.[0];
    if (!selectedDoctorId && firstDoctor) {
      setSelectedDoctorId(firstDoctor.id);
    }
  }, [doctorsQuery.data, selectedDoctorId]);

  const activeDoctorId = selectedDoctor?.id ?? selectedDoctorId ?? 0;

  const slotsQuery = useQuery({
    queryKey: schedulingQueryKeys.availableSlots(activeDoctorId, selectedDate),
    queryFn: () => schedulingApi.getAvailableSlots(activeDoctorId, selectedDate),
    enabled: activeDoctorId > 0 && Boolean(selectedDate),
  });

  const servicesQuery = useQuery({
    queryKey: schedulingQueryKeys.services(selectedDoctor?.specialtyId),
    queryFn: () => schedulingApi.getPublicServices(selectedDoctor?.specialtyId),
    enabled: Boolean(selectedDoctor?.specialtyId),
  });

  const bookMutation = useMutation({
    mutationFn: () => {
      if (!selectedSlotId) {
        throw new Error('Vui lòng chọn khung giờ khám.');
      }
      return schedulingApi.bookAppointment({
        scheduleSlotId: selectedSlotId,
        medicalServiceId: selectedServiceId ? Number(selectedServiceId) : null,
        symptomsNote: symptomsNote.trim() || null,
      });
    },
    onSuccess: (appointment) => {
      setBookedAppointment(appointment);
      setQrModalAppointmentId(appointment.id);
      setSelectedSlotId(null);
      setSymptomsNote('');
      void queryClient.invalidateQueries({ queryKey: schedulingQueryKeys.all });
    },
  });

  const isBookingLocked = bookingStatusQuery.data?.isBookingLocked ?? false;
  const bookingError = bookMutation.isError ? toApiError(bookMutation.error) : null;

  return (
    <div className="space-y-6">
      <header className="rounded-2xl bg-gradient-to-r from-teal-700 to-teal-900 p-6 text-white shadow-sm">
        <div className="flex flex-col justify-between gap-4 sm:flex-row sm:items-center">
          <div>
            <span className="inline-flex items-center gap-1.5 rounded-full bg-white/15 px-3 py-1 text-xs font-semibold text-teal-100">
              <CalendarCheck className="h-3.5 w-3.5" />
              Vai trò 3 · Đặt lịch khám
            </span>
            <h1 className="mt-2 text-2xl font-bold">Đặt lịch khám bệnh</h1>
            <p className="mt-1 text-sm text-teal-100">
              Chọn bác sĩ, ngày khám và khung giờ trống. Phiếu QR check-in sẽ được cấp ngay sau khi đặt lịch thành công.
            </p>
          </div>
          <Button
            variant="outline"
            className="border-white/30 bg-white/10 text-white hover:bg-white/20"
            onClick={() => navigate('/appointments/my')}
          >
            Xem lịch hẹn của tôi
          </Button>
        </div>
      </header>

      {isBookingLocked && bookingStatusQuery.data ? (
        <div className="flex items-start gap-3 rounded-2xl border border-rose-200 bg-rose-50 p-4 text-rose-900">
          <Lock className="mt-0.5 h-5 w-5 shrink-0 text-rose-600" />
          <div className="text-sm">
            <p className="font-bold">Tài khoản đang bị tạm khóa đặt lịch</p>
            <p className="mt-1">
              Bạn đã hủy lịch sát giờ {bookingStatusQuery.data.lateCancelCount} lần. Quyền đặt lịch mới sẽ mở lại sau{' '}
              <strong>{formatDateTime(bookingStatusQuery.data.bookingLockedUntilUtc)}</strong>. Bạn vẫn có thể xem hồ sơ và lịch sử khám bình thường.
            </p>
          </div>
        </div>
      ) : bookingStatusQuery.data && bookingStatusQuery.data.lateCancelCount > 0 ? (
        <div className="flex items-start gap-3 rounded-2xl border border-amber-200 bg-amber-50 p-4 text-amber-900">
          <AlertTriangle className="mt-0.5 h-5 w-5 shrink-0 text-amber-600" />
          <p className="text-sm">
            Lưu ý: Bạn hiện có <strong>{bookingStatusQuery.data.lateCancelCount}/3</strong> lần hủy lịch sát giờ (dưới 2 giờ trước giờ khám). Nếu đạt 3 lần trong 30 ngày, hệ thống sẽ tạm khóa đặt lịch 7 ngày.
          </p>
        </div>
      ) : null}

      {bookedAppointment ? (
        <div className="flex flex-col justify-between gap-4 rounded-2xl border border-emerald-200 bg-emerald-50 p-5 sm:flex-row sm:items-center">
          <div className="flex items-start gap-3">
            <CheckCircle2 className="mt-0.5 h-6 w-6 shrink-0 text-emerald-600" />
            <div>
              <h2 className="text-base font-bold text-emerald-950">
                Đặt lịch thành công · Mã {bookedAppointment.appointmentCode}
              </h2>
              <p className="mt-1 text-sm text-emerald-800">
                Bác sĩ: <strong>{bookedAppointment.doctorFullName}</strong> · Ngày{' '}
                {bookedAppointment.appointmentDate} (
                {formatTimeRange(bookedAppointment.startTimeUtc, bookedAppointment.endTimeUtc)})
              </p>
            </div>
          </div>
          <div className="flex shrink-0 gap-2">
            <Button size="sm" onClick={() => setQrModalAppointmentId(bookedAppointment.id)}>
              Mở phiếu QR
            </Button>
            <Button size="sm" variant="outline" onClick={() => navigate('/appointments/my')}>
              Lịch hẹn của tôi
            </Button>
          </div>
        </div>
      ) : null}

      <div className="grid gap-6 lg:grid-cols-12">
        {/* Cột trái: Chọn bác sĩ */}
        <div className="space-y-4 rounded-2xl border border-slate-200 bg-white p-5 shadow-sm lg:col-span-5">
          <div className="flex items-center justify-between">
            <h2 className="text-base font-bold text-slate-900">1. Chọn bác sĩ</h2>
            <Badge tone="teal">{doctorsQuery.data?.length ?? 0} bác sĩ</Badge>
          </div>

          <div className="relative">
            <Search className="pointer-events-none absolute top-1/2 left-3 h-4 w-4 -translate-y-1/2 text-slate-400" />
            <input
              type="search"
              value={doctorSearch}
              onChange={(e) => setDoctorSearch(e.target.value)}
              placeholder="Tìm tên bác sĩ hoặc học vị..."
              className="w-full rounded-xl border border-slate-300 py-2 pr-3 pl-9 text-sm outline-none focus:border-teal-600 focus:ring-2 focus:ring-teal-500/20"
            />
          </div>

          {doctorsQuery.isLoading ? (
            <div className="py-8 text-center text-sm text-slate-500">Đang tải danh sách bác sĩ...</div>
          ) : (doctorsQuery.data?.length ?? 0) === 0 ? (
            <div className="rounded-xl border border-dashed border-slate-200 p-6 text-center text-sm text-slate-500">
              Không tìm thấy bác sĩ phù hợp.
            </div>
          ) : (
            <div className="max-h-[420px] space-y-2.5 overflow-y-auto pr-1">
              {doctorsQuery.data!.map((doc) => {
                const isSelected = doc.id === activeDoctorId;
                return (
                  <button
                    key={doc.id}
                    type="button"
                    onClick={() => {
                      setSelectedDoctorId(doc.id);
                      setSelectedSlotId(null);
                      setSelectedServiceId('');
                    }}
                    className={`w-full rounded-xl border p-3.5 text-left transition ${
                      isSelected
                        ? 'border-teal-600 bg-teal-50/70 ring-1 ring-teal-600'
                        : 'border-slate-200 bg-white hover:border-slate-300 hover:bg-slate-50'
                    }`}
                  >
                    <div className="flex items-start justify-between gap-2">
                      <div>
                        <p className="font-semibold text-slate-900">
                          {doc.degree} {doc.fullName}
                        </p>
                        <p className="mt-0.5 text-xs text-slate-500">
                          {doc.specialtyName} · {doc.experienceYears} năm kinh nghiệm
                        </p>
                      </div>
                      {isSelected ? <Badge tone="teal">Đang chọn</Badge> : null}
                    </div>
                  </button>
                );
              })}
            </div>
          )}
        </div>

        {/* Cột phải: Chọn ngày, khung giờ trống & xác nhận */}
        <div className="space-y-5 rounded-2xl border border-slate-200 bg-white p-5 shadow-sm lg:col-span-7">
          <div className="flex flex-col justify-between gap-3 border-b border-slate-100 pb-4 sm:flex-row sm:items-center">
            <div>
              <h2 className="text-base font-bold text-slate-900">2. Chọn ngày &amp; khung giờ trống</h2>
              {selectedDoctor ? (
                <p className="mt-0.5 flex items-center gap-1.5 text-xs text-slate-500">
                  <Stethoscope className="h-3.5 w-3.5 text-teal-600" />
                  {selectedDoctor.degree} {selectedDoctor.fullName} ({selectedDoctor.specialtyName})
                </p>
              ) : null}
            </div>
            <div>
              <label htmlFor="booking-date" className="sr-only">
                Ngày khám
              </label>
              <input
                id="booking-date"
                type="date"
                min={getTodayDateString()}
                value={selectedDate}
                onChange={(e) => {
                  setSelectedDate(e.target.value);
                  setSelectedSlotId(null);
                }}
                className="rounded-xl border border-slate-300 px-3 py-2 text-sm font-medium text-slate-800 outline-none focus:border-teal-600 focus:ring-2 focus:ring-teal-500/20"
              />
            </div>
          </div>

          <div>
            {!activeDoctorId ? (
              <p className="text-sm text-slate-500">Vui lòng chọn bác sĩ để xem khung giờ trống.</p>
            ) : slotsQuery.isLoading ? (
              <div className="py-8 text-center text-sm text-slate-500">Đang tải khung giờ trống...</div>
            ) : (slotsQuery.data?.length ?? 0) === 0 ? (
              <div className="rounded-xl border border-dashed border-slate-200 bg-slate-50 p-6 text-center text-sm text-slate-500">
                Bác sĩ chưa có khung giờ trống nào vào ngày {selectedDate}. Vui lòng thử chọn ngày khác.
              </div>
            ) : (
              <div className="grid grid-cols-2 gap-2.5 sm:grid-cols-3">
                {slotsQuery.data!.map((slot) => {
                  const isPicked = selectedSlotId === slot.id;
                  return (
                    <button
                      key={slot.id}
                      type="button"
                      onClick={() => setSelectedSlotId(slot.id)}
                      className={`flex items-center justify-center gap-1.5 rounded-xl border px-3 py-2.5 text-sm font-semibold transition ${
                        isPicked
                          ? 'border-teal-600 bg-teal-600 text-white shadow-sm'
                          : 'border-slate-200 bg-white text-slate-700 hover:border-teal-400 hover:bg-teal-50/50'
                      }`}
                    >
                      <Clock className="h-4 w-4" />
                      {formatTimeRange(slot.startTimeUtc, slot.endTimeUtc)}
                    </button>
                  );
                })}
              </div>
            )}
          </div>

          <div className="space-y-4 border-t border-slate-100 pt-4">
            <h2 className="text-base font-bold text-slate-900">3. Thông tin khám bệnh</h2>

            <div>
              <label htmlFor="booking-service" className="mb-1.5 block text-sm font-medium text-slate-700">
                Dịch vụ khám (tùy chọn)
              </label>
              <select
                id="booking-service"
                value={selectedServiceId}
                onChange={(e) => setSelectedServiceId(e.target.value ? Number(e.target.value) : '')}
                className="w-full rounded-xl border border-slate-300 bg-white px-3 py-2.5 text-sm outline-none focus:border-teal-600 focus:ring-2 focus:ring-teal-500/20"
              >
                <option value="">-- Khám chuyên khoa tổng quát --</option>
                {(servicesQuery.data ?? []).map((srv) => (
                  <option key={srv.id} value={srv.id}>
                    {srv.name} ({srv.price.toLocaleString('vi-VN')} đ)
                  </option>
                ))}
              </select>
            </div>

            <div>
              <label htmlFor="booking-symptoms" className="mb-1.5 block text-sm font-medium text-slate-700">
                Triệu chứng / Ghi chú cho bác sĩ
              </label>
              <textarea
                id="booking-symptoms"
                rows={3}
                maxLength={1000}
                value={symptomsNote}
                onChange={(e) => setSymptomsNote(e.target.value)}
                placeholder="Mô tả ngắn gọn triệu chứng, thời gian khởi phát..."
                className="w-full rounded-xl border border-slate-300 px-3 py-2.5 text-sm outline-none focus:border-teal-600 focus:ring-2 focus:ring-teal-500/20"
              />
            </div>

            {bookingError ? (
              <div className="rounded-xl border border-rose-200 bg-rose-50 px-4 py-3 text-sm text-rose-700">
                {bookingError.message}
              </div>
            ) : null}

            <div className="flex justify-end">
              <Button
                disabled={!selectedSlotId || isBookingLocked}
                isLoading={bookMutation.isPending}
                onClick={() => bookMutation.mutate()}
              >
                Xác nhận đặt lịch khám
              </Button>
            </div>
          </div>
        </div>
      </div>

      {qrModalAppointmentId ? (
        <QrTicketModal
          appointmentId={qrModalAppointmentId}
          isOpen={Boolean(qrModalAppointmentId)}
          onClose={() => setQrModalAppointmentId(null)}
        />
      ) : null}
    </div>
  );
}
