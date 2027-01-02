import { http } from '@/lib/http';
import type {
  AppointmentStatus,
  PagedResult,
  PaymentStatus,
} from '@/features/medical-records/api/medicalRecordsApi';

export type ScheduleSlotStatus = 'Available' | 'Booked' | 'Locked';

export interface PublicDoctorDto {
  id: number;
  userId: number;
  fullName: string;
  avatarUrl: string | null;
  degree: string;
  specialtyId: number;
  specialtyName: string;
  experienceYears: number;
  bio: string;
}

export interface PublicServiceDto {
  id: number;
  specialtyId: number;
  name: string;
  description: string | null;
  price: number;
  durationMinutes: number;
  isActive: boolean;
}

export interface ScheduleSlotDto {
  id: number;
  doctorId: number;
  doctorFullName: string;
  workDate: string;
  startTimeUtc: string;
  endTimeUtc: string;
  status: ScheduleSlotStatus;
}

export interface BatchCreateSlotsResultDto {
  createdCount: number;
  skippedOverlapCount: number;
  createdSlots: ScheduleSlotDto[];
}

export interface AppointmentDto {
  id: number;
  appointmentCode: string;
  patientId: number;
  patientFullName: string;
  patientPhone: string | null;
  doctorId: number;
  doctorFullName: string;
  doctorSpecialtyName: string | null;
  scheduleSlotId: number | null;
  medicalServiceId: number | null;
  serviceName: string | null;
  appointmentDate: string;
  startTimeUtc: string;
  endTimeUtc: string;
  status: AppointmentStatus;
  paymentStatus: PaymentStatus;
  paidAtUtc: string | null;
  symptomsNote: string | null;
  checkedInAtUtc: string | null;
  completedAtUtc: string | null;
  cancelledAtUtc: string | null;
  cancelReason: string | null;
  medicalRecordId: number | null;
  isMedicalRecordFinalized: boolean;
  isLateCancelWindow: boolean;
  createdAtUtc: string;
}

export interface CancelAppointmentResultDto {
  appointmentId: number;
  appointmentCode: string;
  status: AppointmentStatus;
  isLateCancel: boolean;
  lateCancelCount: number;
  bookingLockedUntilUtc: string | null;
}

export interface LateCancelPenaltyDto {
  lateCancelCount: number;
  lastLateCancelAtUtc: string | null;
  bookingLockedUntilUtc: string | null;
  isBookingLocked: boolean;
}

export interface CreateScheduleSlotPayload {
  workDate: string;
  startTimeUtc: string;
  endTimeUtc: string;
  doctorId?: number | null;
}

export interface BatchCreateScheduleSlotsPayload {
  workDate: string;
  startTimeLocal: string;
  endTimeLocal: string;
  slotDurationMinutes: number;
  doctorId?: number | null;
}

export interface UpdateScheduleSlotPayload {
  startTimeUtc?: string;
  endTimeUtc?: string;
  isLocked?: boolean;
}

export interface CreateAppointmentPayload {
  scheduleSlotId: number;
  medicalServiceId?: number | null;
  symptomsNote?: string | null;
}

export interface AdminCreateAppointmentPayload {
  patientId: number;
  scheduleSlotId: number;
  medicalServiceId?: number | null;
  symptomsNote?: string | null;
}

export const schedulingQueryKeys = {
  all: ['scheduling'] as const,
  doctors: (search?: string, specialtyId?: number) =>
    [...schedulingQueryKeys.all, 'doctors', search ?? '', specialtyId ?? null] as const,
  services: (specialtyId?: number) =>
    [...schedulingQueryKeys.all, 'services', specialtyId ?? null] as const,
  availableSlots: (doctorId: number, date: string) =>
    [...schedulingQueryKeys.all, 'available-slots', doctorId, date] as const,
  doctorSchedules: (doctorId?: number | null, fromDate?: string, toDate?: string) =>
    [...schedulingQueryKeys.all, 'doctor-schedules', doctorId ?? null, fromDate ?? '', toDate ?? ''] as const,
  myBookingStatus: () => [...schedulingQueryKeys.all, 'my-booking-status'] as const,
  myAppointments: (tab: string, page: number) =>
    [...schedulingQueryKeys.all, 'my-appointments', tab, page] as const,
  adminAppointments: (params: {
    date?: string;
    status?: AppointmentStatus | '';
    doctorId?: number | '';
    search?: string;
    page: number;
  }) => [...schedulingQueryKeys.all, 'admin-appointments', params] as const,
};

export const schedulingApi = {
  getPublicDoctors: async (
    search?: string,
    specialtyId?: number,
  ): Promise<PublicDoctorDto[]> => {
    const res = await http.get<PublicDoctorDto[]>('/api/doctors', {
      params: {
        search: search?.trim() || undefined,
        specialtyId: specialtyId || undefined,
      },
    });
    return res.data;
  },

  getPublicServices: async (specialtyId?: number): Promise<PublicServiceDto[]> => {
    const res = await http.get<PublicServiceDto[]>('/api/services', {
      params: specialtyId ? { specialtyId } : undefined,
    });
    return res.data;
  },

  getAvailableSlots: async (doctorId: number, date: string): Promise<ScheduleSlotDto[]> => {
    const res = await http.get<ScheduleSlotDto[]>(`/api/doctors/${doctorId}/slots`, {
      params: { date },
    });
    return res.data;
  },

  // Patient
  getMyBookingStatus: async (): Promise<LateCancelPenaltyDto> => {
    const res = await http.get<LateCancelPenaltyDto>('/api/patient/me/booking-status');
    return res.data;
  },

  bookAppointment: async (payload: CreateAppointmentPayload): Promise<AppointmentDto> => {
    const res = await http.post<AppointmentDto>('/api/patient/appointments', payload);
    return res.data;
  },

  getMyAppointments: async (
    tab: 'upcoming' | 'history' | 'all' = 'upcoming',
    page = 1,
    pageSize = 20,
  ): Promise<PagedResult<AppointmentDto>> => {
    const res = await http.get<PagedResult<AppointmentDto>>('/api/patient/appointments', {
      params: { tab, page, pageSize },
    });
    return res.data;
  },

  cancelMyAppointment: async (
    appointmentId: number,
    reason?: string,
  ): Promise<CancelAppointmentResultDto> => {
    const res = await http.post<CancelAppointmentResultDto>(
      `/api/patient/appointments/${appointmentId}/cancel`,
      { reason: reason?.trim() || null },
    );
    return res.data;
  },

  // Doctor / Admin Schedules
  getDoctorSchedules: async (params: {
    doctorId?: number | null;
    fromDate?: string;
    toDate?: string;
  }): Promise<ScheduleSlotDto[]> => {
    const res = await http.get<ScheduleSlotDto[]>('/api/doctor/schedules', {
      params: {
        doctorId: params.doctorId ?? undefined,
        fromDate: params.fromDate || undefined,
        toDate: params.toDate || undefined,
      },
    });
    return res.data;
  },

  createScheduleSlot: async (payload: CreateScheduleSlotPayload): Promise<ScheduleSlotDto> => {
    const res = await http.post<ScheduleSlotDto>('/api/doctor/schedules', payload);
    return res.data;
  },

  batchCreateScheduleSlots: async (
    payload: BatchCreateScheduleSlotsPayload,
  ): Promise<BatchCreateSlotsResultDto> => {
    const res = await http.post<BatchCreateSlotsResultDto>('/api/doctor/schedules/batch', payload);
    return res.data;
  },

  updateScheduleSlot: async (
    slotId: number,
    payload: UpdateScheduleSlotPayload,
  ): Promise<ScheduleSlotDto> => {
    const res = await http.put<ScheduleSlotDto>(`/api/doctor/schedules/${slotId}`, payload);
    return res.data;
  },

  deleteScheduleSlot: async (slotId: number): Promise<void> => {
    await http.delete(`/api/doctor/schedules/${slotId}`);
  },

  // Admin Appointments
  getAdminAppointments: async (params: {
    date?: string;
    status?: AppointmentStatus | '';
    doctorId?: number | '';
    search?: string;
    page?: number;
    pageSize?: number;
  }): Promise<PagedResult<AppointmentDto>> => {
    const res = await http.get<PagedResult<AppointmentDto>>('/api/admin/appointments', {
      params: {
        date: params.date || undefined,
        status: params.status || undefined,
        doctorId: params.doctorId || undefined,
        search: params.search?.trim() || undefined,
        page: params.page ?? 1,
        pageSize: params.pageSize ?? 20,
      },
    });
    return res.data;
  },

  adminCreateAppointment: async (
    payload: AdminCreateAppointmentPayload,
  ): Promise<AppointmentDto> => {
    const res = await http.post<AppointmentDto>('/api/admin/appointments', payload);
    return res.data;
  },

  adminUpdateAppointmentStatus: async (
    appointmentId: number,
    status: AppointmentStatus,
    reason?: string,
  ): Promise<AppointmentDto> => {
    const res = await http.patch<AppointmentDto>(
      `/api/admin/appointments/${appointmentId}/status`,
      { status, reason: reason?.trim() || null },
    );
    return res.data;
  },
};
