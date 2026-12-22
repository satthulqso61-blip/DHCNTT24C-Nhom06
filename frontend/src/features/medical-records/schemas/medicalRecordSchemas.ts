import { z } from 'zod';

export const prescriptionItemSchema = z.object({
  medicationName: z
    .string()
    .trim()
    .min(1, 'Vui lòng nhập tên thuốc.')
    .max(200, 'Tên thuốc tối đa 200 ký tự.'),
  dosage: z
    .string()
    .trim()
    .min(1, 'Vui lòng nhập liều dùng.')
    .max(100, 'Liều dùng tối đa 100 ký tự.'),
  frequency: z
    .string()
    .trim()
    .min(1, 'Vui lòng nhập tần suất dùng.')
    .max(100, 'Tần suất tối đa 100 ký tự.'),
  durationDays: z
    .number({ invalid_type_error: 'Số ngày phải là số nguyên.' })
    .int('Số ngày phải là số nguyên.')
    .min(1, 'Tối thiểu 1 ngày.')
    .max(365, 'Tối đa 365 ngày.'),
  instructions: z.string().trim().max(500, 'Hướng dẫn tối đa 500 ký tự.').optional(),
});

export const medicalRecordFormSchema = z.object({
  chiefComplaint: z
    .string()
    .trim()
    .min(1, 'Vui lòng nhập lý do khám / triệu chứng chính.')
    .max(500, 'Tối đa 500 ký tự.'),
  clinicalFindings: z.string().trim().max(2000, 'Tối đa 2000 ký tự.').optional(),
  diagnosisCode: z.string().trim().max(32, 'Mã chẩn đoán tối đa 32 ký tự.').optional(),
  diagnosisSummary: z
    .string()
    .trim()
    .min(1, 'Vui lòng nhập chẩn đoán.')
    .max(1000, 'Tối đa 1000 ký tự.'),
  treatmentPlan: z
    .string()
    .trim()
    .min(1, 'Vui lòng nhập phác đồ điều trị / lời dặn.')
    .max(2000, 'Tối đa 2000 ký tự.'),
  doctorNotes: z.string().trim().max(2000, 'Tối đa 2000 ký tự.').optional(),
  followUpDate: z.string().optional(),
  prescriptions: z.array(prescriptionItemSchema).optional(),
});

export type MedicalRecordFormValues = z.infer<typeof medicalRecordFormSchema>;
