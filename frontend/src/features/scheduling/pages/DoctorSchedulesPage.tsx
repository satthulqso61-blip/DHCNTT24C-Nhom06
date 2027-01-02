import { useEffect, useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { zodResolver } from '@hookform/resolvers/zod';
import { useForm } from 'react-hook-form';
import { CalendarClock, Edit2, Lock, Plus, Trash2, Unlock } from 'lucide-react';
import { Badge } from '@/components/Badge';
import { Button } from '@/components/Button';
import { Modal } from '@/components/Modal';
import { useAuth } from '@/features/auth/context/useAuth';
import { toApiError } from '@/lib/errors';
import {
  schedulingApi,
  schedulingQueryKeys,
  type ScheduleSlotDto,
  type ScheduleSlotStatus,
} from '../api/schedulingApi';
import {
  batchCreateScheduleSchema,
  type BatchCreateScheduleFormValues,
} from '../schemas/schedulingSchemas';

const SLOT_STATUS_BADGE: Record<
  ScheduleSlotStatus,
  { label: string; tone: 'emerald' | 'sky' | 'amber' }
> = {
  Available: { label: 'Còn trống', tone: 'emerald' },
  Booked: { label: 'Đã đặt', tone: 'sky' },
  Locked: { label: 'Đã khóa', tone: 'amber' },
};

function getDateOffset(days: number): string {
  const target = new Date(Date.now() + days * 86_400_000);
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

function toLocalTimeInput(iso: string): string {
  const d = new Date(iso);
  const hh = String(d.getHours()).padStart(2, '0');
  const mm = String(d.getMinutes()).padStart(2, '0');
  return `${hh}:${mm}`;
}

function combineDateAndLocalTimeToUtcIso(workDate: string, timeLocal: string): string {
  return new Date(`${workDate}T${timeLocal}:00+07:00`).toISOString();
}

export function DoctorSchedulesPage() {
  const { user } = useAuth();
  const isAdmin = user?.role === 'ADMIN';
  const queryClient = useQueryClient();

  const [selectedDoctorId, setSelectedDoctorId] = useState<number | null>(null);
  const [fromDate, setFromDate] = useState(getDateOffset(0));
  const [toDate, setToDate] = useState(getDateOffset(14));
  const [isBatchModalOpen, setIsBatchModalOpen] = useState(false);
  const [editSlot, setEditSlot] = useState<ScheduleSlotDto | null>(null);
  const [editStartTime, setEditStartTime] = useState('08:00');
  const [editEndTime, setEditEndTime] = useState('08:30');
  const [feedback, setFeedback] = useState<string | null>(null);

  const doctorsQuery = useQuery({
    queryKey: schedulingQueryKeys.doctors(),
    queryFn: () => schedulingApi.getPublicDoctors(),
    enabled: isAdmin,
  });

  useEffect(() => {
    const firstDoctor = doctorsQuery.data?.[0];
    if (isAdmin && !selectedDoctorId && firstDoctor) {
      setSelectedDoctorId(firstDoctor.id);
    }
  }, [isAdmin, selectedDoctorId, doctorsQuery.data]);

  const schedulesQuery = useQuery({
    queryKey: schedulingQueryKeys.doctorSchedules(isAdmin ? selectedDoctorId : null, fromDate, toDate),
    queryFn: () =>
      schedulingApi.getDoctorSchedules({
        doctorId: isAdmin ? selectedDoctorId : null,
        fromDate,
        toDate,
      }),
    enabled: !isAdmin || Boolean(selectedDoctorId),
  });

  const {
    register,
    handleSubmit,
    reset,
    formState: { errors },
  } = useForm<BatchCreateScheduleFormValues>({
    resolver: zodResolver(batchCreateScheduleSchema),
    defaultValues: {
      workDate: getDateOffset(1),
      startTimeLocal: '08:00',
      endTimeLocal: '11:30',
      slotDurationMinutes: 30,
    },
  });

  const batchCreateMutation = useMutation({
    mutationFn: (values: BatchCreateScheduleFormValues) =>
      schedulingApi.batchCreateScheduleSlots({
        ...values,
        doctorId: isAdmin ? selectedDoctorId : null,
      }),
    onSuccess: (res) => {
      setIsBatchModalOpen(false);
      reset();
      setFeedback(
        `Đã tạo ${res.createdCount} khung giờ mới${res.skippedOverlapCount > 0 ? ` (bỏ qua ${res.skippedOverlapCount} khung bị trùng/quá khứ)` : ''}.`,
      );
      void queryClient.invalidateQueries({ queryKey: schedulingQueryKeys.all });
    },
  });

  const updateSlotMutation = useMutation({
    mutationFn: ({
      slotId,
      startTimeUtc,
      endTimeUtc,
      isLocked,
    }: {
      slotId: number;
      startTimeUtc?: string;
      endTimeUtc?: string;
      isLocked?: boolean;
    }) => schedulingApi.updateScheduleSlot(slotId, { startTimeUtc, endTimeUtc, isLocked }),
    onSuccess: () => {
      setEditSlot(null);
      void queryClient.invalidateQueries({ queryKey: schedulingQueryKeys.all });
    },
  });

  const deleteSlotMutation = useMutation({
    mutationFn: (slotId: number) => schedulingApi.deleteScheduleSlot(slotId),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: schedulingQueryKeys.all });
    },
  });

  const groupedByDate = useMemo(() => {
    const groups = new Map<string, ScheduleSlotDto[]>();
    for (const slot of schedulesQuery.data ?? []) {
      const list = groups.get(slot.workDate) ?? [];
      list.push(slot);
      groups.set(slot.workDate, list);
    }
    return Array.from(groups.entries());
  }, [schedulesQuery.data]);

  return (
    <div className="space-y-6">
      <header className="flex flex-col justify-between gap-4 rounded-2xl border border-slate-200 bg-white p-6 shadow-sm sm:flex-row sm:items-center">
        <div>
          <div className="flex items-center gap-2 text-teal-700">
            <CalendarClock className="h-5 w-5" />
            <span className="text-xs font-semibold uppercase tracking-wider">Vai trò 3 · Lịch làm việc</span>
          </div>
          <h1 className="mt-1 text-2xl font-bold text-slate-900">Lịch làm việc của bác sĩ</h1>
          <p className="mt-1 text-sm text-slate-500">
            Tạo khung giờ khám theo ca, chỉnh sửa, khóa/mở hoặc xóa các khung giờ chưa có bệnh nhân đặt.
          </p>
        </div>
        <Button leftIcon={<Plus className="h-4 w-4" />} onClick={() => setIsBatchModalOpen(true)}>
          Tạo khung giờ khám
        </Button>
      </header>

      <div className="flex flex-wrap items-end gap-4 rounded-2xl border border-slate-200 bg-white p-4 shadow-sm">
        {isAdmin ? (
          <div className="min-w-[220px] flex-1">
            <label htmlFor="admin-doc-select" className="mb-1 block text-xs font-semibold text-slate-600">
              Chọn bác sĩ
            </label>
            <select
              id="admin-doc-select"
              value={selectedDoctorId ?? ''}
              onChange={(e) => setSelectedDoctorId(Number(e.target.value))}
              className="w-full rounded-xl border border-slate-300 bg-white px-3 py-2 text-sm outline-none focus:border-teal-600"
            >
              {(doctorsQuery.data ?? []).map((d) => (
                <option key={d.id} value={d.id}>
                  {d.degree} {d.fullName} ({d.specialtyName})
                </option>
              ))}
            </select>
          </div>
        ) : null}

        <div>
          <label htmlFor="from-date" className="mb-1 block text-xs font-semibold text-slate-600">
            Từ ngày
          </label>
          <input
            id="from-date"
            type="date"
            value={fromDate}
            onChange={(e) => setFromDate(e.target.value)}
            className="rounded-xl border border-slate-300 px-3 py-2 text-sm outline-none focus:border-teal-600"
          />
        </div>

        <div>
          <label htmlFor="to-date" className="mb-1 block text-xs font-semibold text-slate-600">
            Đến ngày
          </label>
          <input
            id="to-date"
            type="date"
            value={toDate}
            onChange={(e) => setToDate(e.target.value)}
            className="rounded-xl border border-slate-300 px-3 py-2 text-sm outline-none focus:border-teal-600"
          />
        </div>
      </div>

      {feedback ? (
        <div className="rounded-2xl border border-emerald-200 bg-emerald-50 px-4 py-3 text-sm text-emerald-900">
          {feedback}
        </div>
      ) : null}

      {schedulesQuery.isLoading ? (
        <div className="rounded-2xl border border-slate-200 bg-white p-10 text-center text-sm text-slate-500">
          Đang tải lịch làm việc...
        </div>
      ) : groupedByDate.length === 0 ? (
        <div className="rounded-2xl border border-dashed border-slate-300 bg-white p-10 text-center text-sm text-slate-500">
          Chưa có khung giờ nào trong khoảng thời gian này. Nhấn &ldquo;Tạo khung giờ khám&rdquo; để bắt đầu.
        </div>
      ) : (
        <div className="space-y-5">
          {groupedByDate.map(([workDate, slots]) => (
            <section key={workDate} className="rounded-2xl border border-slate-200 bg-white p-5 shadow-sm">
              <div className="mb-4 flex items-center justify-between border-b border-slate-100 pb-3">
                <h2 className="text-base font-bold text-slate-900">Ngày {workDate}</h2>
                <span className="text-xs font-medium text-slate-500">{slots.length} khung giờ</span>
              </div>
              <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
                {slots.map((slot) => {
                  const badge = SLOT_STATUS_BADGE[slot.status];
                  const isBooked = slot.status === 'Booked';
                  return (
                    <div
                      key={slot.id}
                      className="flex items-center justify-between rounded-xl border border-slate-200 p-3.5"
                    >
                      <div>
                        <p className="text-sm font-bold text-slate-900">
                          {formatTimeRange(slot.startTimeUtc, slot.endTimeUtc)}
                        </p>
                        <div className="mt-1">
                          <Badge tone={badge.tone}>{badge.label}</Badge>
                        </div>
                      </div>

                      {!isBooked ? (
                        <div className="flex items-center gap-1">
                          <button
                            type="button"
                            title="Sửa khung giờ"
                            onClick={() => {
                              setEditSlot(slot);
                              setEditStartTime(toLocalTimeInput(slot.startTimeUtc));
                              setEditEndTime(toLocalTimeInput(slot.endTimeUtc));
                            }}
                            className="rounded-lg p-1.5 text-slate-500 hover:bg-slate-100 hover:text-slate-800"
                          >
                            <Edit2 className="h-4 w-4" />
                          </button>
                          <button
                            type="button"
                            title={slot.status === 'Locked' ? 'Mở khóa' : 'Khóa khung giờ'}
                            onClick={() =>
                              updateSlotMutation.mutate({
                                slotId: slot.id,
                                isLocked: slot.status !== 'Locked',
                              })
                            }
                            className="rounded-lg p-1.5 text-slate-500 hover:bg-slate-100 hover:text-amber-600"
                          >
                            {slot.status === 'Locked' ? (
                              <Unlock className="h-4 w-4" />
                            ) : (
                              <Lock className="h-4 w-4" />
                            )}
                          </button>
                          <button
                            type="button"
                            title="Xóa khung giờ"
                            onClick={() => {
                              if (window.confirm('Bạn có chắc muốn xóa khung giờ này?')) {
                                deleteSlotMutation.mutate(slot.id);
                              }
                            }}
                            className="rounded-lg p-1.5 text-slate-500 hover:bg-rose-50 hover:text-rose-600"
                          >
                            <Trash2 className="h-4 w-4" />
                          </button>
                        </div>
                      ) : null}
                    </div>
                  );
                })}
              </div>
            </section>
          ))}
        </div>
      )}

      {/* Modal tạo khung giờ theo ca */}
      <Modal
        isOpen={isBatchModalOpen}
        onClose={() => setIsBatchModalOpen(false)}
        title="Tạo khung giờ làm việc theo ca"
      >
        <form
          className="space-y-4"
          onSubmit={handleSubmit((values) => batchCreateMutation.mutate(values))}
        >
          <div>
            <label htmlFor="batch-work-date" className="mb-1 block text-sm font-medium text-slate-700">
              Ngày làm việc
            </label>
            <input
              id="batch-work-date"
              type="date"
              min={getDateOffset(0)}
              {...register('workDate')}
              className="w-full rounded-xl border border-slate-300 px-3 py-2 text-sm outline-none focus:border-teal-600"
            />
            {errors.workDate ? (
              <p className="mt-1 text-xs text-rose-600">{errors.workDate.message}</p>
            ) : null}
          </div>

          <div className="grid grid-cols-2 gap-3">
            <div>
              <label htmlFor="batch-start" className="mb-1 block text-sm font-medium text-slate-700">
                Giờ bắt đầu
              </label>
              <input
                id="batch-start"
                type="time"
                {...register('startTimeLocal')}
                className="w-full rounded-xl border border-slate-300 px-3 py-2 text-sm outline-none focus:border-teal-600"
              />
              {errors.startTimeLocal ? (
                <p className="mt-1 text-xs text-rose-600">{errors.startTimeLocal.message}</p>
              ) : null}
            </div>
            <div>
              <label htmlFor="batch-end" className="mb-1 block text-sm font-medium text-slate-700">
                Giờ kết thúc
              </label>
              <input
                id="batch-end"
                type="time"
                {...register('endTimeLocal')}
                className="w-full rounded-xl border border-slate-300 px-3 py-2 text-sm outline-none focus:border-teal-600"
              />
              {errors.endTimeLocal ? (
                <p className="mt-1 text-xs text-rose-600">{errors.endTimeLocal.message}</p>
              ) : null}
            </div>
          </div>

          <div>
            <label htmlFor="batch-duration" className="mb-1 block text-sm font-medium text-slate-700">
              Thời lượng mỗi khung giờ (phút)
            </label>
            <select
              id="batch-duration"
              {...register('slotDurationMinutes')}
              className="w-full rounded-xl border border-slate-300 bg-white px-3 py-2 text-sm outline-none focus:border-teal-600"
            >
              <option value={15}>15 phút</option>
              <option value={20}>20 phút</option>
              <option value={30}>30 phút</option>
              <option value={45}>45 phút</option>
              <option value={60}>60 phút</option>
            </select>
          </div>

          {batchCreateMutation.isError ? (
            <p className="text-sm text-rose-600">{toApiError(batchCreateMutation.error).message}</p>
          ) : null}

          <div className="flex justify-end gap-2">
            <Button variant="outline" type="button" onClick={() => setIsBatchModalOpen(false)}>
              Hủy
            </Button>
            <Button type="submit" isLoading={batchCreateMutation.isPending}>
              Sinh khung giờ
            </Button>
          </div>
        </form>
      </Modal>

      {/* Modal sửa khung giờ */}
      <Modal
        isOpen={Boolean(editSlot)}
        onClose={() => setEditSlot(null)}
        title="Sửa khung giờ làm việc"
      >
        {editSlot ? (
          <div className="space-y-4">
            <p className="text-sm text-slate-600">Ngày làm việc: {editSlot.workDate}</p>
            <div className="grid grid-cols-2 gap-3">
              <div>
                <label className="mb-1 block text-sm font-medium text-slate-700">Giờ bắt đầu</label>
                <input
                  type="time"
                  value={editStartTime}
                  onChange={(e) => setEditStartTime(e.target.value)}
                  className="w-full rounded-xl border border-slate-300 px-3 py-2 text-sm outline-none focus:border-teal-600"
                />
              </div>
              <div>
                <label className="mb-1 block text-sm font-medium text-slate-700">Giờ kết thúc</label>
                <input
                  type="time"
                  value={editEndTime}
                  onChange={(e) => setEditEndTime(e.target.value)}
                  className="w-full rounded-xl border border-slate-300 px-3 py-2 text-sm outline-none focus:border-teal-600"
                />
              </div>
            </div>

            {updateSlotMutation.isError ? (
              <p className="text-sm text-rose-600">{toApiError(updateSlotMutation.error).message}</p>
            ) : null}

            <div className="flex justify-end gap-2">
              <Button variant="outline" onClick={() => setEditSlot(null)}>
                Đóng
              </Button>
              <Button
                isLoading={updateSlotMutation.isPending}
                onClick={() =>
                  updateSlotMutation.mutate({
                    slotId: editSlot.id,
                    startTimeUtc: combineDateAndLocalTimeToUtcIso(editSlot.workDate, editStartTime),
                    endTimeUtc: combineDateAndLocalTimeToUtcIso(editSlot.workDate, editEndTime),
                  })
                }
              >
                Lưu thay đổi
              </Button>
            </div>
          </div>
        ) : null}
      </Modal>
    </div>
  );
}
