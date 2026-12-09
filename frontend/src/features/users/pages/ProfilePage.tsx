import { useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  AlertTriangle,
  CheckCircle2,
  KeyRound,
  RefreshCw,
  Stethoscope,
  User as UserIcon,
} from 'lucide-react';
import { Badge } from '@/components/Badge';
import { Button } from '@/components/Button';
import { Input } from '@/components/Input';
import { Select } from '@/components/Select';
import { toApiError } from '@/lib/errors';
import { cn } from '@/lib/cn';
import type { UserProfileDto } from '@/types/auth';
import { userQueryKeys, usersApi } from '../api/usersApi';
import {
  changePasswordSchema,
  updateProfileSchema,
  type ChangePasswordFormValues,
  type UpdateProfileFormValues,
} from '../schemas/userSchemas';

type ProfileTab = 'info' | 'password';

interface ProfilePageProps {
  onProfileUpdated: (user: UserProfileDto) => void;
}

export function ProfilePage({ onProfileUpdated }: ProfilePageProps) {
  const [activeTab, setActiveTab] = useState<ProfileTab>('info');
  const [feedback, setFeedback] = useState<{ type: 'success' | 'error'; message: string } | null>(
    null,
  );
  const queryClient = useQueryClient();

  const profileQuery = useQuery({
    queryKey: userQueryKeys.me(),
    queryFn: usersApi.getMyProfile,
  });

  const profileForm = useForm<UpdateProfileFormValues>({
    resolver: zodResolver(updateProfileSchema),
    defaultValues: {
      fullName: '',
      phone: '',
      avatarUrl: '',
      address: '',
      gender: '',
      dateOfBirth: '',
    },
  });

  const passwordForm = useForm<ChangePasswordFormValues>({
    resolver: zodResolver(changePasswordSchema),
    defaultValues: {
      currentPassword: '',
      newPassword: '',
      confirmNewPassword: '',
    },
  });

  useEffect(() => {
    if (!profileQuery.data) return;
    const u = profileQuery.data;
    profileForm.reset({
      fullName: u.fullName,
      phone: u.phone ?? '',
      avatarUrl: u.avatarUrl ?? '',
      address: u.address ?? '',
      gender: u.gender ?? '',
      dateOfBirth: u.dateOfBirth ?? '',
    });
  }, [profileQuery.data, profileForm]);

  const updateProfileMutation = useMutation({
    mutationFn: usersApi.updateMyProfile,
    onSuccess: (updatedUser) => {
      queryClient.setQueryData(userQueryKeys.me(), updatedUser);
      onProfileUpdated(updatedUser);
      setFeedback({ type: 'success', message: 'Cập nhật thông tin cá nhân thành công.' });
    },
    onError: (error) => {
      const apiErr = toApiError(error);
      setFeedback({ type: 'error', message: apiErr.message });
      for (const [field, messages] of Object.entries(apiErr.fieldErrors)) {
        if (messages[0]) {
          profileForm.setError(field as keyof UpdateProfileFormValues, {
            type: 'server',
            message: messages[0],
          });
        }
      }
    },
  });

  const changePasswordMutation = useMutation({
    mutationFn: usersApi.changePassword,
    onSuccess: () => {
      passwordForm.reset();
      setFeedback({
        type: 'success',
        message: 'Đổi mật khẩu thành công. Các phiên đăng nhập cũ đã được thu hồi.',
      });
    },
    onError: (error) => {
      const apiErr = toApiError(error);
      setFeedback({ type: 'error', message: apiErr.message });
      if (apiErr.code === 'user.invalid_current_password') {
        passwordForm.setError('currentPassword', { type: 'server', message: apiErr.message });
      }
    },
  });

  const onProfileSubmit = (values: UpdateProfileFormValues) => {
    setFeedback(null);
    updateProfileMutation.mutate({
      fullName: values.fullName,
      phone: values.phone || null,
      avatarUrl: values.avatarUrl || null,
      address: values.address || null,
      gender: values.gender || null,
      dateOfBirth: values.dateOfBirth || null,
    });
  };

  const onPasswordSubmit = (values: ChangePasswordFormValues) => {
    setFeedback(null);
    changePasswordMutation.mutate({
      currentPassword: values.currentPassword,
      newPassword: values.newPassword,
    });
  };

  if (profileQuery.isLoading) {
    return (
      <div className="space-y-4">
        <div className="h-28 animate-pulse rounded-2xl bg-slate-200" />
        <div className="h-96 animate-pulse rounded-2xl bg-slate-200" />
      </div>
    );
  }

  if (profileQuery.isError) {
    const apiErr = toApiError(profileQuery.error);
    return (
      <div className="rounded-2xl border border-rose-200 bg-rose-50 p-6 text-rose-800">
        <p className="font-semibold">Không thể tải hồ sơ cá nhân</p>
        <p className="mt-1 text-sm">{apiErr.message}</p>
        <Button
          variant="outline"
          size="sm"
          className="mt-4"
          onClick={() => profileQuery.refetch()}
          leftIcon={<RefreshCw className="h-4 w-4" />}
        >
          Thử lại
        </Button>
      </div>
    );
  }

  const profile = profileQuery.data;
  if (!profile) {
    return (
      <div className="rounded-2xl border border-slate-200 bg-white p-8 text-center text-slate-600">
        Chưa có dữ liệu hồ sơ cá nhân.
      </div>
    );
  }

  return (
    <div className="space-y-6">
      {/* Thẻ tóm tắt tài khoản */}
      <div className="rounded-2xl bg-white p-6 shadow-xs ring-1 ring-slate-200">
        <div className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
          <div className="flex items-center gap-4">
            {profile.avatarUrl ? (
              <img
                src={profile.avatarUrl}
                alt={profile.fullName}
                className="h-16 w-16 rounded-2xl object-cover ring-2 ring-teal-100"
              />
            ) : (
              <div className="flex h-16 w-16 items-center justify-center rounded-2xl bg-teal-600 text-2xl font-bold text-white">
                {profile.fullName.charAt(0).toUpperCase()}
              </div>
            )}
            <div>
              <div className="flex flex-wrap items-center gap-2">
                <h1 className="text-xl font-bold text-slate-900">{profile.fullName}</h1>
                <Badge tone="teal">{profile.role}</Badge>
                <Badge tone={profile.status === 'ACTIVE' ? 'emerald' : 'rose'}>
                  {profile.status === 'ACTIVE' ? 'Đang hoạt động' : 'Đã khóa'}
                </Badge>
              </div>
              <p className="mt-1 text-sm text-slate-500">{profile.email}</p>
            </div>
          </div>

          <div className="rounded-xl bg-slate-50 px-4 py-3 text-sm ring-1 ring-slate-200">
            <p className="text-xs font-medium text-slate-500">Số lần hủy lịch muộn (30 ngày)</p>
            <p className="mt-0.5 text-lg font-bold text-slate-900">{profile.lateCancelCount} / 3</p>
          </div>
        </div>

        {profile.isBookingLocked && profile.bookingLockedUntil ? (
          <div className="mt-4 flex items-start gap-3 rounded-xl border border-amber-200 bg-amber-50 p-4 text-sm text-amber-900">
            <AlertTriangle className="mt-0.5 h-5 w-5 shrink-0 text-amber-600" />
            <div>
              <p className="font-semibold">Tài khoản đang bị tạm khóa quyền đặt lịch mới</p>
              <p className="mt-0.5">
                Thời gian mở khóa dự kiến:{' '}
                <strong>{new Date(profile.bookingLockedUntil).toLocaleString('vi-VN')}</strong>.
              </p>
            </div>
          </div>
        ) : null}

        {profile.doctorProfile ? (
          <div className="mt-4 rounded-xl border border-sky-200 bg-sky-50/70 p-4 text-sm text-sky-950">
            <div className="flex items-center gap-2 font-semibold text-sky-900">
              <Stethoscope className="h-4 w-4" />
              Hồ sơ chuyên môn Bác sĩ
            </div>
            <div className="mt-2 grid grid-cols-1 gap-2 sm:grid-cols-3">
              <p>
                <span className="text-slate-600">Học vị:</span>{' '}
                <strong>{profile.doctorProfile.degree}</strong>
              </p>
              <p>
                <span className="text-slate-600">Kinh nghiệm:</span>{' '}
                <strong>{profile.doctorProfile.experienceYears} năm</strong>
              </p>
              <p>
                <span className="text-slate-600">Mã chuyên khoa:</span>{' '}
                <strong>#{profile.doctorProfile.specialtyId}</strong>
              </p>
            </div>
            {profile.doctorProfile.bio ? (
              <p className="mt-2 text-slate-700">{profile.doctorProfile.bio}</p>
            ) : null}
          </div>
        ) : null}
      </div>

      {/* Khu vực 2 Tab */}
      <div className="rounded-2xl bg-white p-6 shadow-xs ring-1 ring-slate-200">
        <div className="flex flex-wrap gap-2 border-b border-slate-200 pb-4" role="tablist">
          <button
            type="button"
            role="tab"
            aria-selected={activeTab === 'info'}
            onClick={() => {
              setActiveTab('info');
              setFeedback(null);
            }}
            className={cn(
              'inline-flex cursor-pointer items-center gap-2 rounded-xl px-4 py-2 text-sm font-semibold transition-colors',
              activeTab === 'info'
                ? 'bg-teal-600 text-white'
                : 'bg-slate-100 text-slate-700 hover:bg-slate-200',
            )}
          >
            <UserIcon className="h-4 w-4" />
            Cập nhật thông tin cá nhân
          </button>
          <button
            type="button"
            role="tab"
            aria-selected={activeTab === 'password'}
            onClick={() => {
              setActiveTab('password');
              setFeedback(null);
            }}
            className={cn(
              'inline-flex cursor-pointer items-center gap-2 rounded-xl px-4 py-2 text-sm font-semibold transition-colors',
              activeTab === 'password'
                ? 'bg-teal-600 text-white'
                : 'bg-slate-100 text-slate-700 hover:bg-slate-200',
            )}
          >
            <KeyRound className="h-4 w-4" />
            Đổi mật khẩu
          </button>
        </div>

        {feedback ? (
          <div
            role="status"
            className={cn(
              'mt-5 flex items-center gap-2.5 rounded-xl border px-4 py-3 text-sm',
              feedback.type === 'success'
                ? 'border-emerald-200 bg-emerald-50 text-emerald-800'
                : 'border-rose-200 bg-rose-50 text-rose-800',
            )}
          >
            {feedback.type === 'success' ? (
              <CheckCircle2 className="h-4 w-4 shrink-0" />
            ) : (
              <AlertTriangle className="h-4 w-4 shrink-0" />
            )}
            <span>{feedback.message}</span>
          </div>
        ) : null}

        {activeTab === 'info' ? (
          <form
            onSubmit={profileForm.handleSubmit(onProfileSubmit)}
            className="mt-6 space-y-5"
            noValidate
          >
            <div className="grid grid-cols-1 gap-5 sm:grid-cols-2">
              <Input
                label="Họ và tên"
                required
                error={profileForm.formState.errors.fullName?.message}
                {...profileForm.register('fullName')}
              />
              <Input
                label="Số điện thoại"
                placeholder="0901234567"
                error={profileForm.formState.errors.phone?.message}
                {...profileForm.register('phone')}
              />
              <Select
                label="Giới tính"
                placeholder="Chọn giới tính"
                options={[
                  { value: 'MALE', label: 'Nam' },
                  { value: 'FEMALE', label: 'Nữ' },
                  { value: 'OTHER', label: 'Khác' },
                ]}
                error={profileForm.formState.errors.gender?.message}
                {...profileForm.register('gender')}
              />
              <Input
                label="Ngày sinh"
                type="date"
                error={profileForm.formState.errors.dateOfBirth?.message}
                {...profileForm.register('dateOfBirth')}
              />
            </div>

            <Input
              label="Địa chỉ liên hệ"
              placeholder="Số nhà, đường, quận/huyện, thành phố"
              error={profileForm.formState.errors.address?.message}
              {...profileForm.register('address')}
            />

            <Input
              label="Ảnh đại diện (Avatar URL)"
              placeholder="https://example.com/avatar.jpg"
              error={profileForm.formState.errors.avatarUrl?.message}
              {...profileForm.register('avatarUrl')}
            />

            <div className="flex justify-end">
              <Button type="submit" isLoading={updateProfileMutation.isPending}>
                Lưu thay đổi
              </Button>
            </div>
          </form>
        ) : (
          <form
            onSubmit={passwordForm.handleSubmit(onPasswordSubmit)}
            className="mt-6 max-w-lg space-y-4"
            noValidate
          >
            <Input
              label="Mật khẩu hiện tại"
              type="password"
              required
              error={passwordForm.formState.errors.currentPassword?.message}
              {...passwordForm.register('currentPassword')}
            />
            <Input
              label="Mật khẩu mới"
              type="password"
              hint="Tối thiểu 8 ký tự, gồm chữ hoa, chữ thường và chữ số."
              required
              error={passwordForm.formState.errors.newPassword?.message}
              {...passwordForm.register('newPassword')}
            />
            <Input
              label="Xác nhận mật khẩu mới"
              type="password"
              required
              error={passwordForm.formState.errors.confirmNewPassword?.message}
              {...passwordForm.register('confirmNewPassword')}
            />

            <div className="pt-2">
              <Button type="submit" isLoading={changePasswordMutation.isPending}>
                Cập nhật mật khẩu
              </Button>
            </div>
          </form>
        )}
      </div>
    </div>
  );
}
