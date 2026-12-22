import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { useNavigate } from 'react-router-dom';
import { ShieldCheck, Stethoscope, UserPlus, LogIn, Sparkles, AlertCircle } from 'lucide-react';
import { Button } from '@/components/Button';
import { Input } from '@/components/Input';
import { Select } from '@/components/Select';
import { ApiError, toApiError } from '@/lib/errors';
import { cn } from '@/lib/cn';
import type { UserRole } from '@/types/auth';
import { useAuth } from '../context/useAuth';
import {
  loginSchema,
  registerSchema,
  type LoginFormValues,
  type RegisterFormValues,
} from '../schemas/authSchemas';

type AuthTab = 'login' | 'register';

interface QuickAccount {
  label: string;
  roleLabel: string;
  email: string;
  password: string;
}

const QUICK_ACCOUNTS: QuickAccount[] = [
  {
    label: 'Quản trị viên',
    roleLabel: 'ADMIN',
    email: 'admin@clinichub.vn',
    password: 'Clinic@123',
  },
  {
    label: 'Bác sĩ mẫu',
    roleLabel: 'DOCTOR',
    email: 'doctor@clinichub.vn',
    password: 'Clinic@123',
  },
  {
    label: 'Bệnh nhân mẫu',
    roleLabel: 'PATIENT',
    email: 'patient@clinichub.vn',
    password: 'Clinic@123',
  },
];

function getDefaultRouteForRole(role: UserRole): string {
  return role === 'ADMIN' ? '/admin/users' : '/profile';
}

export function LoginPage() {
  const [activeTab, setActiveTab] = useState<AuthTab>('login');
  const [serverError, setServerError] = useState<string | null>(null);
  const { login, register: registerAccount } = useAuth();
  const navigate = useNavigate();

  const loginForm = useForm<LoginFormValues>({
    resolver: zodResolver(loginSchema),
    defaultValues: {
      email: '',
      password: '',
    },
  });

  const registerForm = useForm<RegisterFormValues>({
    resolver: zodResolver(registerSchema),
    defaultValues: {
      fullName: '',
      email: '',
      phone: '',
      gender: '',
      dateOfBirth: '',
      address: '',
      password: '',
      confirmPassword: '',
    },
  });

  const handleQuickFill = (account: QuickAccount) => {
    setActiveTab('login');
    setServerError(null);
    loginForm.setValue('email', account.email, { shouldValidate: true });
    loginForm.setValue('password', account.password, { shouldValidate: true });
  };

  const applyServerErrors = <T extends Record<string, unknown>>(
    err: ApiError,
    setError: (name: keyof T & string, error: { type: string; message: string }) => void,
    allowedFields: readonly string[],
  ) => {
    setServerError(err.message);
    for (const [field, messages] of Object.entries(err.fieldErrors)) {
      if (allowedFields.includes(field) && messages[0]) {
        setError(field as keyof T & string, { type: 'server', message: messages[0] });
      }
    }
  };

  const onLoginSubmit = async (values: LoginFormValues) => {
    setServerError(null);
    try {
      const response = await login(values);
      navigate(getDefaultRouteForRole(response.user.role), { replace: true });
    } catch (error) {
      const apiError = toApiError(error);
      applyServerErrors<LoginFormValues>(apiError, loginForm.setError, ['email', 'password']);
    }
  };

  const onRegisterSubmit = async (values: RegisterFormValues) => {
    setServerError(null);
    try {
      const response = await registerAccount({
        fullName: values.fullName,
        email: values.email,
        password: values.password,
        phone: values.phone || null,
        gender: values.gender || null,
        dateOfBirth: values.dateOfBirth || null,
        address: values.address || null,
      });
      navigate(getDefaultRouteForRole(response.user.role), { replace: true });
    } catch (error) {
      const apiError = toApiError(error);
      applyServerErrors<RegisterFormValues>(apiError, registerForm.setError, [
        'fullName',
        'email',
        'phone',
        'gender',
        'dateOfBirth',
        'address',
        'password',
      ]);
    }
  };

  return (
    <div className="flex min-h-screen flex-col lg:flex-row">
      {/* Cột giới thiệu bên trái */}
      <div className="relative flex flex-col justify-between bg-gradient-to-br from-teal-700 via-teal-800 to-slate-900 p-8 text-white lg:w-5/12 lg:p-12">
        <div>
          <div className="flex items-center gap-3.5">
            <div className="flex h-12 w-12 items-center justify-center rounded-xl bg-white/15 ring-1 ring-white/25 backdrop-blur-sm">
              <Stethoscope className="h-6 w-6 text-teal-200" />
            </div>
            <div>
              <h1 className="text-2xl font-bold tracking-tight">ClinicHub</h1>
              <p className="text-sm text-teal-200">Nền tảng đặt lịch khám bệnh trực tuyến</p>
            </div>
          </div>

          <div className="mt-10 space-y-5">
            <h2 className="text-3xl leading-snug font-bold sm:text-4xl">
              Chăm sóc sức khỏe chủ động, đặt lịch nhanh chóng không chờ đợi
            </h2>
            <p className="text-base leading-relaxed text-teal-100/90">
              Hệ thống liên thông từ đăng ký lịch khám, phát hành phiếu QR check-in một lần đến lưu
              trữ hồ sơ bệnh án điện tử bảo mật theo phân quyền.
            </p>
          </div>

          <div className="mt-8 space-y-3.5 rounded-2xl bg-white/10 p-5 ring-1 ring-white/15 backdrop-blur-sm">
            <div className="flex items-center gap-2 text-xs font-semibold tracking-wider text-teal-200 uppercase">
              <Sparkles className="h-4 w-4" />
              Điền nhanh tài khoản mẫu (Mật khẩu: Clinic@123)
            </div>
            <div className="grid grid-cols-1 gap-2.5 sm:grid-cols-3 lg:grid-cols-1">
              {QUICK_ACCOUNTS.map((acc) => (
                <button
                  key={acc.email}
                  type="button"
                  onClick={() => handleQuickFill(acc)}
                  className="flex cursor-pointer items-center justify-between rounded-xl bg-white/10 px-4 py-3 text-left text-sm transition-colors hover:bg-white/20"
                >
                  <div>
                    <p className="font-semibold text-white">{acc.label}</p>
                    <p className="text-xs text-teal-100/85">{acc.email}</p>
                  </div>
                  <span className="rounded-md bg-teal-500/30 px-2.5 py-1 font-mono text-xs font-bold text-teal-100">
                    {acc.roleLabel}
                  </span>
                </button>
              ))}
            </div>
          </div>
        </div>

        <div className="mt-8 flex items-center gap-2 text-sm text-teal-200/85">
          <ShieldCheck className="h-4 w-4 shrink-0" />
          <span>Bảo vệ bởi JWT Bearer &amp; HttpOnly Refresh Token xoay vòng</span>
        </div>
      </div>

      {/* Cột Form bên phải */}
      <div className="flex flex-1 items-center justify-center bg-slate-50 p-6 sm:p-10 lg:p-14">
        <div className="w-full max-w-xl rounded-3xl bg-white p-7 shadow-md ring-1 ring-slate-200/90 sm:p-10">
          {/* Thanh chuyển Tab */}
          <div className="grid grid-cols-2 gap-1.5 rounded-2xl bg-slate-100 p-1.5" role="tablist">
            <button
              type="button"
              role="tab"
              aria-selected={activeTab === 'login'}
              onClick={() => {
                setActiveTab('login');
                setServerError(null);
              }}
              className={cn(
                'flex cursor-pointer items-center justify-center gap-2 rounded-xl py-3 text-base font-semibold transition-all',
                activeTab === 'login'
                  ? 'bg-white text-teal-700 shadow-xs'
                  : 'text-slate-600 hover:text-slate-900',
              )}
            >
              <LogIn className="h-5 w-5" />
              Đăng nhập
            </button>
            <button
              type="button"
              role="tab"
              aria-selected={activeTab === 'register'}
              onClick={() => {
                setActiveTab('register');
                setServerError(null);
              }}
              className={cn(
                'flex cursor-pointer items-center justify-center gap-2 rounded-xl py-3 text-base font-semibold transition-all',
                activeTab === 'register'
                  ? 'bg-white text-teal-700 shadow-xs'
                  : 'text-slate-600 hover:text-slate-900',
              )}
            >
              <UserPlus className="h-5 w-5" />
              Đăng ký bệnh nhân
            </button>
          </div>

          {serverError ? (
            <div
              role="alert"
              className="mt-6 flex items-start gap-3 rounded-xl border border-rose-200 bg-rose-50 px-4 py-3.5 text-sm text-rose-700"
            >
              <AlertCircle className="mt-0.5 h-5 w-5 shrink-0" />
              <span>{serverError}</span>
            </div>
          ) : null}

          {activeTab === 'login' ? (
            <form
              onSubmit={loginForm.handleSubmit(onLoginSubmit)}
              className="mt-7 space-y-5"
              noValidate
            >
              <div>
                <h2 className="text-2xl font-bold text-slate-900">Chào mừng quay trở lại</h2>
                <p className="mt-1 text-base text-slate-500">
                  Đăng nhập bằng tài khoản ClinicHub hoặc chọn nhanh tài khoản mẫu bên cạnh.
                </p>
              </div>

              <Input
                label="Email"
                type="email"
                inputSize="lg"
                placeholder="name@clinichub.vn"
                autoComplete="email"
                required
                error={loginForm.formState.errors.email?.message}
                {...loginForm.register('email')}
              />

              <Input
                label="Mật khẩu"
                type="password"
                inputSize="lg"
                placeholder="Nhập mật khẩu của bạn"
                autoComplete="current-password"
                required
                error={loginForm.formState.errors.password?.message}
                {...loginForm.register('password')}
              />

              <Button
                type="submit"
                className="mt-2 h-auto w-full rounded-xl py-3 text-base font-semibold"
                isLoading={loginForm.formState.isSubmitting}
              >
                Đăng nhập hệ thống
              </Button>
            </form>
          ) : (
            <form
              onSubmit={registerForm.handleSubmit(onRegisterSubmit)}
              className="mt-7 space-y-5"
              noValidate
            >
              <div>
                <h2 className="text-2xl font-bold text-slate-900">Tạo tài khoản Bệnh nhân</h2>
                <p className="mt-1 text-base text-slate-500">
                  Đăng ký miễn phí để đặt lịch khám và theo dõi hồ sơ bệnh án của bạn.
                </p>
              </div>

              <Input
                label="Họ và tên"
                inputSize="lg"
                placeholder="Nguyễn Văn A"
                required
                error={registerForm.formState.errors.fullName?.message}
                {...registerForm.register('fullName')}
              />

              <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
                <Input
                  label="Email"
                  type="email"
                  inputSize="lg"
                  placeholder="patient@example.com"
                  required
                  error={registerForm.formState.errors.email?.message}
                  {...registerForm.register('email')}
                />
                <Input
                  label="Số điện thoại"
                  inputSize="lg"
                  placeholder="0901234567"
                  error={registerForm.formState.errors.phone?.message}
                  {...registerForm.register('phone')}
                />
              </div>

              <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
                <Select
                  label="Giới tính"
                  selectSize="lg"
                  placeholder="Chọn giới tính"
                  options={[
                    { value: 'MALE', label: 'Nam' },
                    { value: 'FEMALE', label: 'Nữ' },
                    { value: 'OTHER', label: 'Khác' },
                  ]}
                  error={registerForm.formState.errors.gender?.message}
                  {...registerForm.register('gender')}
                />
                <Input
                  label="Ngày sinh"
                  type="date"
                  inputSize="lg"
                  error={registerForm.formState.errors.dateOfBirth?.message}
                  {...registerForm.register('dateOfBirth')}
                />
              </div>

              <Input
                label="Địa chỉ"
                inputSize="lg"
                placeholder="Số nhà, đường, quận/huyện, tỉnh/thành"
                error={registerForm.formState.errors.address?.message}
                {...registerForm.register('address')}
              />

              <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
                <Input
                  label="Mật khẩu"
                  type="password"
                  inputSize="lg"
                  placeholder="Ít nhất 8 ký tự"
                  required
                  error={registerForm.formState.errors.password?.message}
                  {...registerForm.register('password')}
                />
                <Input
                  label="Xác nhận mật khẩu"
                  type="password"
                  inputSize="lg"
                  placeholder="Nhập lại mật khẩu"
                  required
                  error={registerForm.formState.errors.confirmPassword?.message}
                  {...registerForm.register('confirmPassword')}
                />
              </div>

              <Button
                type="submit"
                className="mt-2 h-auto w-full rounded-xl py-3 text-base font-semibold"
                isLoading={registerForm.formState.isSubmitting}
              >
                Hoàn tất đăng ký
              </Button>
            </form>
          )}
        </div>
      </div>
    </div>
  );
}
