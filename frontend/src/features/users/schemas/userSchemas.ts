import { z } from 'zod';

export const updateProfileSchema = z.object({
  fullName: z
    .string()
    .trim()
    .min(2, 'Họ và tên tối thiểu 2 ký tự.')
    .max(150, 'Họ và tên tối đa 150 ký tự.'),
  phone: z
    .string()
    .trim()
    .refine(
      (val) => val === '' || /^[0-9+\-\s()]{8,20}$/.test(val),
      'Số điện thoại không hợp lệ (8-20 ký tự).',
    ),
  avatarUrl: z
    .string()
    .trim()
    .refine((val) => {
      if (val === '') return true;
      try {
        new URL(val);
        return true;
      } catch {
        return false;
      }
    }, 'Avatar URL phải là đường dẫn tuyệt đối hợp lệ (https://...).'),
  address: z.string().trim().max(300, 'Địa chỉ tối đa 300 ký tự.'),
  gender: z.enum(['', 'MALE', 'FEMALE', 'OTHER']),
  dateOfBirth: z.string(),
});

export type UpdateProfileFormValues = z.infer<typeof updateProfileSchema>;

export const changePasswordSchema = z
  .object({
    currentPassword: z.string().min(1, 'Vui lòng nhập mật khẩu hiện tại.'),
    newPassword: z
      .string()
      .min(8, 'Mật khẩu mới tối thiểu 8 ký tự.')
      .regex(/[A-Z]/, 'Mật khẩu mới phải có ít nhất 1 chữ hoa.')
      .regex(/[a-z]/, 'Mật khẩu mới phải có ít nhất 1 chữ thường.')
      .regex(/[0-9]/, 'Mật khẩu mới phải có ít nhất 1 chữ số.'),
    confirmNewPassword: z.string().min(1, 'Vui lòng xác nhận mật khẩu mới.'),
  })
  .refine((data) => data.newPassword !== data.currentPassword, {
    message: 'Mật khẩu mới phải khác mật khẩu hiện tại.',
    path: ['newPassword'],
  })
  .refine((data) => data.newPassword === data.confirmNewPassword, {
    message: 'Xác nhận mật khẩu mới không khớp.',
    path: ['confirmNewPassword'],
  });

export type ChangePasswordFormValues = z.infer<typeof changePasswordSchema>;

export const createDoctorSchema = z.object({
  fullName: z
    .string()
    .trim()
    .min(2, 'Họ và tên tối thiểu 2 ký tự.')
    .max(150, 'Họ và tên tối đa 150 ký tự.'),
  email: z.string().trim().min(1, 'Vui lòng nhập email.').email('Email không đúng định dạng.'),
  password: z
    .string()
    .min(8, 'Mật khẩu tối thiểu 8 ký tự.')
    .regex(/[A-Z]/, 'Mật khẩu phải có ít nhất 1 chữ hoa.')
    .regex(/[a-z]/, 'Mật khẩu phải có ít nhất 1 chữ thường.')
    .regex(/[0-9]/, 'Mật khẩu phải có ít nhất 1 chữ số.'),
  phone: z
    .string()
    .trim()
    .refine(
      (val) => val === '' || /^[0-9+\-\s()]{8,20}$/.test(val),
      'Số điện thoại không hợp lệ.',
    ),
  address: z.string().trim().max(300, 'Địa chỉ tối đa 300 ký tự.'),
  gender: z.enum(['', 'MALE', 'FEMALE', 'OTHER']),
  dateOfBirth: z.string(),
  specialtyId: z
    .number({ invalid_type_error: 'Vui lòng nhập mã chuyên khoa hợp lệ.' })
    .int('Mã chuyên khoa phải là số nguyên.')
    .positive('Chuyên khoa phải lớn hơn 0.'),
  degree: z
    .string()
    .trim()
    .min(2, 'Học vị / chức danh tối thiểu 2 ký tự.')
    .max(100, 'Học vị tối đa 100 ký tự.'),
  experienceYears: z
    .number({ invalid_type_error: 'Số năm kinh nghiệm phải là số nguyên.' })
    .int('Số năm kinh nghiệm phải là số nguyên.')
    .min(0, 'Số năm kinh nghiệm không âm.')
    .max(70, 'Số năm kinh nghiệm tối đa 70.'),
  bio: z.string().trim().max(2000, 'Tiểu sử tối đa 2000 ký tự.'),
});

export type CreateDoctorFormValues = z.infer<typeof createDoctorSchema>;
