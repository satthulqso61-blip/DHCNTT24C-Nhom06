import { http } from '@/lib/http';

export type AppointmentStatus =
  | 'Confirmed'
  | 'CheckedIn'
  | 'Completed'
  | 'Cancelled'
  | 'NoShow';

export type PaymentStatus = 'Unpaid' | 'Paid' | 'Refunded';

export type CheckInTokenStatus = 'Active' | 'Used' | 'Revoked' | 'Expired';

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
}

export interface QrTicketDto {
  appointmentId: number;
  appointmentCode: string;
  appointmentDate: string;
  qrPayload: string;
  status: CheckInTokenStatus;
  validFromUtc: string;
  expiresAtUtc: string;
}

export interface QrVerificationDto {
  appointmentId: number;
  appointmentCode: string;
  appointmentDate: string;
  startTimeUtc: string;
  endTimeUtc: string;
  patientId: number;
  patientFullName: string;
  doctorId: number;
  doctorFullName: string;
  serviceName: string | null;
  appointmentStatus: AppointmentStatus;
  paymentStatus: PaymentStatus;
  tokenStatus: CheckInTokenStatus;
}

export interface CheckInResultDto {
  appointmentId: number;
  appointmentCode: string;
  patientFullName: string;
  doctorFullName: string;
  appointmentDate: string;
  checkedInAtUtc: string;
  status: AppointmentStatus;
  paymentStatus: PaymentStatus;
}

export interface DoctorAppointmentItemDto {
  appointmentId: number;
  appointmentCode: string;
  appointmentDate: string;
  startTimeUtc: string;
  endTimeUtc: string;
  patientId: number;
  patientFullName: string;
  patientPhone: string | null;
  serviceName: string | null;
  symptomsNote: string | null;
  status: AppointmentStatus;
  paymentStatus: PaymentStatus;
  checkedInAtUtc: string | null;
  completedAtUtc: string | null;
  medicalRecordId: number | null;
  isMedicalRecordFinalized: boolean;
}

export interface PrescriptionDto {
  id: number;
  medicationName: string;
  dosage: string;
  frequency: string;
  durationDays: number;
  instructions: string | null;
}

export interface PrescriptionItemRequest {
  medicationName: string;
  dosage: string;
  frequency: string;
  durationDays: number;
  instructions?: string | null;
}

export interface MedicalRecordDto {
  id: number;
  appointmentId: number;
  appointmentCode: string;
  appointmentDate: string;
  patientId: number;
  patientFullName: string;
  doctorId: number;
  doctorFullName: string;
  chiefComplaint: string;
  clinicalFindings: string | null;
  diagnosisCode: string | null;
  diagnosisSummary: string;
  treatmentPlan: string;
  doctorNotes: string | null;
  followUpDate: string | null;
  isFinalized: boolean;
  finalizedAtUtc: string | null;
  createdAtUtc: string;
  updatedAtUtc: string | null;
  prescriptions: PrescriptionDto[];
}

export interface MedicalRecordSummaryDto {
  id: number;
  appointmentId: number;
  appointmentCode: string;
  appointmentDate: string;
  doctorId: number;
  doctorFullName: string;
  diagnosisCode: string | null;
  diagnosisSummary: string;
  isFinalized: boolean;
  finalizedAtUtc: string | null;
}

export interface SaveMedicalRecordRequest {
  appointmentId: number;
  chiefComplaint: string;
  clinicalFindings?: string | null;
  diagnosisCode?: string | null;
  diagnosisSummary: string;
  treatmentPlan: string;
  doctorNotes?: string | null;
  followUpDate?: string | null;
  prescriptions?: PrescriptionItemRequest[];
  finalizeNow?: boolean;
}

export interface UpdateMedicalRecordRequest {
  chiefComplaint: string;
  clinicalFindings?: string | null;
  diagnosisCode?: string | null;
  diagnosisSummary: string;
  treatmentPlan: string;
  doctorNotes?: string | null;
  followUpDate?: string | null;
  prescriptions?: PrescriptionItemRequest[];
}

export interface PaymentConfirmationDto {
  appointmentId: number;
  appointmentCode: string;
  paymentStatus: PaymentStatus;
  paidAtUtc: string;
  paidConfirmedByUserId: number;
  paymentNote: string | null;
}

export const medicalRecordsApi = {
  // Patient: QR tickets
  getQrTicket: async (appointmentId: number): Promise<QrTicketDto> => {
    const res = await http.get<QrTicketDto>(`/api/patient/appointments/${appointmentId}/qr-ticket`);
    return res.data;
  },

  reissueQrTicket: async (appointmentId: number): Promise<QrTicketDto> => {
    const res = await http.post<QrTicketDto>(
      `/api/patient/appointments/${appointmentId}/qr-ticket`,
      {},
    );
    return res.data;
  },

  // Patient: Medical records
  getMyMedicalRecords: async (
    page = 1,
    pageSize = 20,
  ): Promise<PagedResult<MedicalRecordSummaryDto>> => {
    const res = await http.get<PagedResult<MedicalRecordSummaryDto>>(
      '/api/patient/me/medical-records',
      { params: { page, pageSize } },
    );
    return res.data;
  },

  getMyMedicalRecordDetail: async (medicalRecordId: number): Promise<MedicalRecordDto> => {
    const res = await http.get<MedicalRecordDto>(
      `/api/patient/me/medical-records/${medicalRecordId}`,
    );
    return res.data;
  },

  // Doctor: Today queue & QR check-in
  getDoctorAppointmentsToday: async (date?: string): Promise<DoctorAppointmentItemDto[]> => {
    const res = await http.get<DoctorAppointmentItemDto[]>('/api/doctor/appointments/today', {
      params: date ? { date } : undefined,
    });
    return res.data;
  },

  verifyQrCheckIn: async (qrPayload: string): Promise<QrVerificationDto> => {
    const res = await http.post<QrVerificationDto>('/api/doctor/check-ins/verify', { qrPayload });
    return res.data;
  },

  confirmQrCheckIn: async (qrPayload: string): Promise<CheckInResultDto> => {
    const res = await http.post<CheckInResultDto>('/api/doctor/check-ins/confirm', { qrPayload });
    return res.data;
  },

  // Doctor: Medical records
  saveMedicalRecord: async (payload: SaveMedicalRecordRequest): Promise<MedicalRecordDto> => {
    const res = await http.post<MedicalRecordDto>('/api/doctor/medical-records', payload);
    return res.data;
  },

  updateMedicalRecord: async (
    medicalRecordId: number,
    payload: UpdateMedicalRecordRequest,
  ): Promise<MedicalRecordDto> => {
    const res = await http.put<MedicalRecordDto>(
      `/api/doctor/medical-records/${medicalRecordId}`,
      payload,
    );
    return res.data;
  },

  finalizeMedicalRecord: async (medicalRecordId: number): Promise<MedicalRecordDto> => {
    const res = await http.post<MedicalRecordDto>(
      `/api/doctor/medical-records/${medicalRecordId}/finalize`,
      {},
    );
    return res.data;
  },

  markAppointmentCompleted: async (appointmentId: number): Promise<DoctorAppointmentItemDto> => {
    const res = await http.post<DoctorAppointmentItemDto>(
      `/api/doctor/appointments/${appointmentId}/complete`,
      {},
    );
    return res.data;
  },

  getDoctorMedicalRecordDetail: async (medicalRecordId: number): Promise<MedicalRecordDto> => {
    const res = await http.get<MedicalRecordDto>(`/api/doctor/medical-records/${medicalRecordId}`);
    return res.data;
  },

  // Admin: Payment confirmation & QR check-in
  adminConfirmPayment: async (
    appointmentId: number,
    note?: string,
  ): Promise<PaymentConfirmationDto> => {
    const res = await http.patch<PaymentConfirmationDto>(
      `/api/admin/appointments/${appointmentId}/payment/confirm`,
      { note: note?.trim() || null },
    );
    return res.data;
  },
};
