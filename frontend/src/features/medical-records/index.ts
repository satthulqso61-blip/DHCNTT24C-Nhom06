export {
  QrTicketModal,
  type QrTicketModalProps,
} from './components/QrTicketModal';
export {
  PatientMedicalRecordModal,
  type PatientMedicalRecordModalProps,
} from './components/PatientMedicalRecordModal';
export {
  ConfirmPaymentButton,
  type ConfirmPaymentButtonProps,
} from './components/ConfirmPaymentButton';
export { QrScannerPanel } from './components/QrScannerPanel';
export { DoctorTodayPage } from './pages/DoctorTodayPage';
export { DoctorMedicalRecordPage } from './pages/DoctorMedicalRecordPage';
export { medicalRecordsApi } from './api/medicalRecordsApi';
export type {
  AppointmentStatus,
  PaymentStatus,
  CheckInTokenStatus,
  QrTicketDto,
  QrVerificationDto,
  CheckInResultDto,
  DoctorAppointmentItemDto,
  PrescriptionDto,
  MedicalRecordDto,
  MedicalRecordSummaryDto,
  PaymentConfirmationDto,
} from './api/medicalRecordsApi';
