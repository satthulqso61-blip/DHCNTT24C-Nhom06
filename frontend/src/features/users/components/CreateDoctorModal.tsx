import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { useMutation } from '@tanstack/react-query';
import { AlertCircle } from 'lucide-react';
import { Button } from '@/components/Button';
import { Input } from '@/components/Input';
import { Modal } from '@/components/Modal';
import { Select } from '@/components/Select';
import { toApiError } from '@/lib/errors';
import { usersApi } from '../api/usersApi';
import { createDoctorSchema, type CreateDoctorFormValues } from '../schemas/userSchemas';

interface CreateDoctorModalProps {
  isOpen: boolean;
  onClose: () => void;
  onSuccess: () => void;
}

const SPECIALTY_SUGGESTIONS = [
  { value: '1', label: '1 · Nội tổng quát' },
  { value: '2', label: '2 · Tai Mũi Họng' },
  { value: '3', label: '3 · Tim mạch' },
  { value: '4', label: '4 · Nhi khoa' },
  { value: '5', label: '5 · Da liễu' },
];

export function CreateDoctorModal({ isOpen, onClose, onSuccess }: CreateDoctorModalProps) {
  const [serverError, setServerError] = useState<string | null>(null);

  const form = useForm<CreateDoctorFormValues>({
    resolver: zodResolver(createDoctorSchema),
    defaultValues: {
      fullName: '',
      email: '',
      password: '',
      phone: '',
      address: '',
      gender: '',
      dateOfBirth: '',
      specialtyId: 1,
      degree: 'BS.CKI',
      experienceYears: 5,
      bio: '',
    },
  });

  const mutation = useMutation({
    mutationFn: usersApi.createDoctor,
    onSuccess: () => {
      form.reset();
      setServerError(null);
      onSuccess();
      onClose();
    },
    onError: (error) => {
      const apiErr = toApiError(error);
      setServerError(apiErr.message);
      for (const [field, messages] of Object.entries(apiErr.fieldErrors)) {
        if (messages[0]) {
          form.setError(field as keyof CreateDoctorFormValues, {
            type: 'server',
            message: messages[0],
          });
        }
      }
    },
  });

  const handleClose = () => {
    setServerError(null);
    onClose();
  };

  const onSubmit = (values: CreateDoctorFormValues) => {
    setServerError(null);
    mutation.mutate({
      fullName: values.fullName,
      email: values.email,
      password: values.password,
      phone: values.phone || null,
      address: values.address || null,
      gender: values.gender || null,
      dateOfBirth: values.dateOfBirth || null,
      specialtyId: values.specialtyId,
      degree: values.degree,
      experienceYears: values.experienceYears,
      bio: values.bio || null,
    });
  };

  return (
    <Modal
      isOpen={isOpen}
      onClose={handleClose}
      title="Cấp tài khoản Bác sĩ mới"
      subtitle="Hệ thống thực hiện transaction tạo đồng thời User (role DOCTOR) và DoctorProfile."
    >
      {serverError ? (
        <div
          role="alert"
          className="mb-4 flex items-start gap-2 rounded-xl border border-rose-200 bg-rose-50 px-4 py-3 text-sm text-rose-700"
        >
          <AlertCircle className="mt-0.5 h-4 w-4 shrink-0" />
          <span>{serverError}</span>
        </div>
      ) : null}

      <form onSubmit={form.handleSubmit(onSubmit)} className="space-y-4" noValidate>
        <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
          <Input
            label="Họ và tên bác sĩ"
            placeholder="BS. Trần Bình"
            required
            error={form.formState.errors.fullName?.message}
            {...form.register('fullName')}
          />
          <Input
            label="Email công việc"
            type="email"
            placeholder="doctor.new@clinichub.vn"
            required
            error={form.formState.errors.email?.message}
            {...form.register('email')}
          />
          <Input
            label="Mật khẩu khởi tạo"
            type="password"
            placeholder="Ít nhất 8 ký tự"
            required
            error={form.formState.errors.password?.message}
            {...form.register('password')}
          />
          <Input
            label="Số điện thoại"
            placeholder="0901234567"
            error={form.formState.errors.phone?.message}
            {...form.register('phone')}
          />
          <Select
            label="Giới tính"
            placeholder="Chọn giới tính"
            options={[
              { value: 'MALE', label: 'Nam' },
              { value: 'FEMALE', label: 'Nữ' },
              { value: 'OTHER', label: 'Khác' },
            ]}
            error={form.formState.errors.gender?.message}
            {...form.register('gender')}
          />
          <Input
            label="Ngày sinh"
            type="date"
            error={form.formState.errors.dateOfBirth?.message}
            {...form.register('dateOfBirth')}
          />
        </div>

        <hr className="border-slate-200" />

        <div className="grid grid-cols-1 gap-4 sm:grid-cols-3">
          <Select
            label="Chuyên khoa (SpecialtyId)"
            required
            options={SPECIALTY_SUGGESTIONS}
            error={form.formState.errors.specialtyId?.message}
            {...form.register('specialtyId', { valueAsNumber: true })}
          />
          <Input
            label="Học vị / Chức danh"
            placeholder="BS.CKI / ThS.BS"
            required
            error={form.formState.errors.degree?.message}
            {...form.register('degree')}
          />
          <Input
            label="Số năm kinh nghiệm"
            type="number"
            min={0}
            max={70}
            required
            error={form.formState.errors.experienceYears?.message}
            {...form.register('experienceYears', { valueAsNumber: true })}
          />
        </div>

        <Input
          label="Địa chỉ phòng khám / liên hệ"
          placeholder="Quận 1, TP. Hồ Chí Minh"
          error={form.formState.errors.address?.message}
          {...form.register('address')}
        />

        <div className="space-y-1.5">
          <label htmlFor="doctor-bio" className="block text-sm font-medium text-slate-700">
            Tiểu sử chuyên môn (Bio)
          </label>
          <textarea
            id="doctor-bio"
            rows={3}
            placeholder="Kinh nghiệm công tác, thế mạnh điều trị..."
            className="block w-full rounded-lg border border-slate-300 bg-white px-3.5 py-2 text-sm text-slate-900 placeholder:text-slate-400 focus:border-teal-600 focus:ring-2 focus:ring-teal-100 focus:outline-none"
            {...form.register('bio')}
          />
          {form.formState.errors.bio?.message ? (
            <p className="text-xs font-medium text-rose-600">
              {form.formState.errors.bio.message}
            </p>
          ) : null}
        </div>

        <div className="flex justify-end gap-3 pt-2">
          <Button variant="outline" onClick={handleClose} disabled={mutation.isPending}>
            Hủy bỏ
          </Button>
          <Button type="submit" isLoading={mutation.isPending}>
            Tạo tài khoản Bác sĩ
          </Button>
        </div>
      </form>
    </Modal>
  );
}
