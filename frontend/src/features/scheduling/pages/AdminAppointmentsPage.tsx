import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { CalendarCheck2, Plus, Search } from 'lucide-react';
import { Badge } from '@/components/Badge';
import { Button } from '@/components/Button';
import { Modal } from '@/components/Modal';
import type { AppointmentStatus } from '@/features/medical-records/api/medicalRecordsApi';
import { ConfirmPaymentButton } from '@/features/medical-records/components/ConfirmPaymentButton';
import { usersApi } from '@/features/users/api/usersApi';
import { toApiError } from '@/lib/errors';
import {
  schedulingApi,
  schedulingQueryKeys,
  type AppointmentDto,
} from '../api/schedulingApi';

const STATUS_LABELS: Record<
  AppointmentStatus,
  { label: string; tone: 'teal' | 'sky' | 'emerald' | 'rose' | 'amber' }
> = {
  Confirmed: { label: 'Đã xác nhận', tone: 'teal' },
  CheckedIn: { label: 'Đã check-in', tone: 'sky' },
  Completed: { label: 'Hoàn thành', tone: 'emerald' },
  Cancelled: { label: 'Đã hủy', tone: 'rose' },
  NoShow: { label: 'Vắng mặt', tone: 'amber' },
};

function getTomorrowDateString(): string {
  const target = new Date(Date.now() + 86_400_000);
  const offsetMs = target.getTimezoneOffset() * 60_000;
  return new Date(target.getTime() - offsetMs).toISOString().slice(0, 10);
}

function formatTimeRange(startIso: string, endIso: string): string {
  const fmt = (iso: string) =>
    new Date(iso).toLocaleTimeString('vi-VN', {
      hour: '2-digit',
      minute: '2-digit',
    });
  return `${fmt(startIso)} - ${fmt(endIso)}`;
}

export function AdminAppointmentsPage() {
  const queryClient = useQueryClient();

  const [dateFilter, setDateFilter] = useState('');
  const [statusFilter, setStatusFilter] = useState<AppointmentStatus | ''>('');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);

  const [isAddModalOpen, setIsAddModalOpen] = useState(false);
  const [patientId, setPatientId] = useState<number | ''>('');
  const [doctorId, setDoctorId] = useState<number | ''>('');
  const [slotDate, setSlotDate] = useState(getTomorrowDateString());
  const [slotId, setSlotId] = useState<number | ''>('');
  const [symptomsNote, setSymptomsNote] = useState('');

  const appointmentsQuery = useQuery({
    queryKey: schedulingQueryKeys.adminAppointments({
      date: dateFilter,
      status: statusFilter,
      search,
      page,
    }),
    queryFn: () =>
      schedulingApi.getAdminAppointments({
        date: dateFilter || undefined,
        status: statusFilter || undefined,
        search: search || undefined,
        page,
        pageSize: 20,
      }),
  });

  const patientsQuery = useQuery({
    queryKey: ['admin-patients-dropdown'],
    queryFn: () => usersApi.getAdminUsers({ page: 1, pageSize: 50, role: 'PATIENT' }),
    enabled: isAddModalOpen,
  });

  const doctorsQuery = useQuery({
    queryKey: schedulingQueryKeys.doctors(),
    queryFn: () => schedulingApi.getPublicDoctors(),
    enabled: isAddModalOpen,
  });

  const availableSlotsQuery = useQuery({
    queryKey: schedulingQueryKeys.availableSlots(Number(doctorId) || 0, slotDate),
    queryFn: () => schedulingApi.getAvailableSlots(Number(doctorId), slotDate),
    enabled: isAddModalOpen && Boolean(doctorId) && Boolean(slotDate),
  });

  const createMutation = useMutation({
    mutationFn: () =>
      schedulingApi.adminCreateAppointment({
        patientId: Number(patientId),
        scheduleSlotId: Number(slotId),
        symptomsNote: symptomsNote.trim() || null,
      }),
    onSuccess: () => {
      setIsAddModalOpen(false);
      setPatientId('');
      setSlotId('');
      setSymptomsNote('');
      void queryClient.invalidateQueries({ queryKey: schedulingQueryKeys.all });
    },
  });

  const updateStatusMutation = useMutation({
    mutationFn: ({
      appointmentId,
      status,
    }: {
      appointmentId: number;
      status: AppointmentStatus;
    }) => schedulingApi.adminUpdateAppointmentStatus(appointmentId, status),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: schedulingQueryKeys.all });
    },
  });

  const items: AppointmentDto[] = appointmentsQuery.data?.items ?? [];

  return (
    <div className="space-y-6">
      <header className="flex flex-col justify-between gap-4 rounded-2xl border border-slate-200 bg-white p-6 shadow-sm sm:flex-row sm:items-center">
        <div>
          <div className="flex items-center gap-2 text-teal-700">
            <CalendarCheck2 className="h-5 w-5" />
            <span className="text-xs font-semibold uppercase tracking-wider">Vai trò 3 &amp; 4 · Quản trị viên</span>
          </div>
          <h1 className="mt-1 text-2xl font-bold text-slate-900">Quản lý lịch hẹn &amp; Thanh toán</h1>
          <p className="mt-1 text-sm text-slate-500">
            Theo dõi toàn bộ lịch hẹn, thêm lịch thay khách (walk-in), cập nhật trạng thái và xác nhận thanh toán.
          </p>
        </div>
        <Button leftIcon={<Plus className="h-4 w-4" />} onClick={() => setIsAddModalOpen(true)}>
          Thêm lịch thay khách
        </Button>
      </header>

      <div className="grid gap-3 rounded-2xl border border-slate-200 bg-white p-4 shadow-sm sm:grid-cols-4">
        <div className="relative sm:col-span-2">
          <Search className="pointer-events-none absolute top-1/2 left-3 h-4 w-4 -translate-y-1/2 text-slate-400" />
          <input
            type="search"
            value={search}
            onChange={(e) => {
              setSearch(e.target.value);
              setPage(1);
            }}
            placeholder="Tìm mã lịch hẹn, tên bệnh nhân, SĐT, bác sĩ..."
            className="w-full rounded-xl border border-slate-300 py-2 pr-3 pl-9 text-sm outline-none focus:border-teal-600"
          />
        </div>
        <input
          type="date"
          value={dateFilter}
          onChange={(e) => {
            setDateFilter(e.target.value);
            setPage(1);
          }}
          className="rounded-xl border border-slate-300 px-3 py-2 text-sm outline-none focus:border-teal-600"
        />
        <select
          value={statusFilter}
          onChange={(e) => {
            setStatusFilter(e.target.value as AppointmentStatus | '');
            setPage(1);
          }}
          className="rounded-xl border border-slate-300 bg-white px-3 py-2 text-sm outline-none focus:border-teal-600"
        >
          <option value="">Tất cả trạng thái</option>
          <option value="Confirmed">Đã xác nhận</option>
          <option value="CheckedIn">Đã check-in</option>
          <option value="Completed">Hoàn thành</option>
          <option value="Cancelled">Đã hủy</option>
          <option value="NoShow">Vắng mặt</option>
        </select>
      </div>

      {updateStatusMutation.isError ? (
        <div className="rounded-xl border border-rose-200 bg-rose-50 px-4 py-3 text-sm text-rose-700">
          {toApiError(updateStatusMutation.error).message}
        </div>
      ) : null}

      <div className="overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-sm">
        <div className="overflow-x-auto">
          <table className="min-w-full divide-y divide-slate-200 text-left text-sm">
            <thead className="bg-slate-50 text-xs font-semibold uppercase text-slate-500">
              <tr>
                <th className="px-4 py-3">Mã / Ngày giờ</th>
                <th className="px-4 py-3">Bệnh nhân</th>
                <th className="px-4 py-3">Bác sĩ</th>
                <th className="px-4 py-3">Trạng thái</th>
                <th className="px-4 py-3">Thanh toán (Vai trò 4)</th>
                <th className="px-4 py-3 text-right">Cập nhật trạng thái</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {appointmentsQuery.isLoading ? (
                <tr>
                  <td colSpan={6} className="px-4 py-10 text-center text-slate-500">
                    Đang tải danh sách lịch hẹn...
                  </td>
                </tr>
              ) : items.length === 0 ? (
                <tr>
                  <td colSpan={6} className="px-4 py-10 text-center text-slate-500">
                    Không có lịch hẹn nào phù hợp bộ lọc.
                  </td>
                </tr>
              ) : (
                items.map((apt) => {
                  const st = STATUS_LABELS[apt.status];
                  return (
                    <tr key={apt.id} className="hover:bg-slate-50/70">
                      <td className="px-4 py-3.5">
                        <p className="font-mono text-xs font-bold text-slate-800">{apt.appointmentCode}</p>
                        <p className="mt-0.5 text-xs text-slate-500">
                          {apt.appointmentDate} · {formatTimeRange(apt.startTimeUtc, apt.endTimeUtc)}
                        </p>
                      </td>
                      <td className="px-4 py-3.5">
                        <p className="font-semibold text-slate-900">{apt.patientFullName}</p>
                        <p className="text-xs text-slate-500">{apt.patientPhone ?? '—'}</p>
                      </td>
                      <td className="px-4 py-3.5 text-slate-700">{apt.doctorFullName}</td>
                      <td className="px-4 py-3.5">
                        <Badge tone={st.tone}>{st.label}</Badge>
                      </td>
                      <td className="px-4 py-3.5">
                        <ConfirmPaymentButton
                          appointmentId={apt.id}
                          paymentStatus={apt.paymentStatus}
                          disabled={apt.status === 'Cancelled'}
                          onConfirmed={() =>
                            void queryClient.invalidateQueries({ queryKey: schedulingQueryKeys.all })
                          }
                        />
                      </td>
                      <td className="px-4 py-3.5 text-right">
                        <div className="inline-flex flex-wrap justify-end gap-1.5">
                          {apt.status === 'Confirmed' ? (
                            <>
                              <Button
                                size="sm"
                                variant="outline"
                                onClick={() =>
                                  updateStatusMutation.mutate({
                                    appointmentId: apt.id,
                                    status: 'CheckedIn',
                                  })
                                }
                              >
                                Check-in
                              </Button>
                              <Button
                                size="sm"
                                variant="outline"
                                onClick={() =>
                                  updateStatusMutation.mutate({
                                    appointmentId: apt.id,
                                    status: 'NoShow',
                                  })
                                }
                              >
                                Vắng mặt
                              </Button>
                              <Button
                                size="sm"
                                variant="danger"
                                onClick={() =>
                                  updateStatusMutation.mutate({
                                    appointmentId: apt.id,
                                    status: 'Cancelled',
                                  })
                                }
                              >
                                Hủy
                              </Button>
                            </>
                          ) : null}
                          {apt.status === 'CheckedIn' ? (
                            <Button
                              size="sm"
                              onClick={() =>
                                updateStatusMutation.mutate({
                                  appointmentId: apt.id,
                                  status: 'Completed',
                                })
                              }
                            >
                              Hoàn thành
                            </Button>
                          ) : null}
                        </div>
                      </td>
                    </tr>
                  );
                })
              )}
            </tbody>
          </table>
        </div>
      </div>

      {/* Modal thêm lịch thay khách */}
      <Modal
        isOpen={isAddModalOpen}
        onClose={() => setIsAddModalOpen(false)}
        title="Thêm lịch hẹn thay khách"
      >
        <div className="space-y-4">
          <div>
            <label htmlFor="admin-patient" className="mb-1 block text-sm font-medium text-slate-700">
              Bệnh nhân
            </label>
            <select
              id="admin-patient"
              value={patientId}
              onChange={(e) => setPatientId(e.target.value ? Number(e.target.value) : '')}
              className="w-full rounded-xl border border-slate-300 bg-white px-3 py-2 text-sm outline-none focus:border-teal-600"
            >
              <option value="">-- Chọn bệnh nhân --</option>
              {(patientsQuery.data?.items ?? []).map((p) => (
                <option key={p.id} value={p.id}>
                  {p.fullName} ({p.phone ?? p.email})
                </option>
              ))}
            </select>
          </div>

          <div className="grid grid-cols-2 gap-3">
            <div>
              <label htmlFor="admin-doctor" className="mb-1 block text-sm font-medium text-slate-700">
                Bác sĩ
              </label>
              <select
                id="admin-doctor"
                value={doctorId}
                onChange={(e) => {
                  setDoctorId(e.target.value ? Number(e.target.value) : '');
                  setSlotId('');
                }}
                className="w-full rounded-xl border border-slate-300 bg-white px-3 py-2 text-sm outline-none focus:border-teal-600"
              >
                <option value="">-- Chọn bác sĩ --</option>
                {(doctorsQuery.data ?? []).map((d) => (
                  <option key={d.id} value={d.id}>
                    {d.degree} {d.fullName}
                  </option>
                ))}
              </select>
            </div>
            <div>
              <label htmlFor="admin-slot-date" className="mb-1 block text-sm font-medium text-slate-700">
                Ngày khám
              </label>
              <input
                id="admin-slot-date"
                type="date"
                value={slotDate}
                onChange={(e) => {
                  setSlotDate(e.target.value);
                  setSlotId('');
                }}
                className="w-full rounded-xl border border-slate-300 px-3 py-2 text-sm outline-none focus:border-teal-600"
              />
            </div>
          </div>

          <div>
            <label htmlFor="admin-slot" className="mb-1 block text-sm font-medium text-slate-700">
              Khung giờ trống
            </label>
            <select
              id="admin-slot"
              value={slotId}
              onChange={(e) => setSlotId(e.target.value ? Number(e.target.value) : '')}
              className="w-full rounded-xl border border-slate-300 bg-white px-3 py-2 text-sm outline-none focus:border-teal-600"
            >
              <option value="">-- Chọn khung giờ --</option>
              {(availableSlotsQuery.data ?? []).map((s) => (
                <option key={s.id} value={s.id}>
                  {formatTimeRange(s.startTimeUtc, s.endTimeUtc)}
                </option>
              ))}
            </select>
          </div>

          <div>
            <label htmlFor="admin-symptoms" className="mb-1 block text-sm font-medium text-slate-700">
              Ghi chú / Triệu chứng
            </label>
            <textarea
              id="admin-symptoms"
              rows={2}
              value={symptomsNote}
              onChange={(e) => setSymptomsNote(e.target.value)}
              className="w-full rounded-xl border border-slate-300 px-3 py-2 text-sm outline-none focus:border-teal-600"
            />
          </div>

          {createMutation.isError ? (
            <p className="text-sm text-rose-600">{toApiError(createMutation.error).message}</p>
          ) : null}

          <div className="flex justify-end gap-2">
            <Button variant="outline" onClick={() => setIsAddModalOpen(false)}>
              Hủy
            </Button>
            <Button
              disabled={!patientId || !slotId}
              isLoading={createMutation.isPending}
              onClick={() => createMutation.mutate()}
            >
              Tạo lịch hẹn
            </Button>
          </div>
        </div>
      </Modal>
    </div>
  );
}
