import { lazy, Suspense, type ReactNode } from 'react';
import { Navigate, Route, Routes } from 'react-router-dom';
import { AppLayout } from '@/components/AppLayout';
import { useAuth } from '@/features/auth/context/useAuth';
import type { UserRole } from '@/types/auth';
import { PlaceholderPage } from './PlaceholderPage';

const LoginPage = lazy(() =>
  import('@/features/auth/pages/LoginPage').then((m) => ({ default: m.LoginPage })),
);
const ProfilePage = lazy(() =>
  import('@/features/users/pages/ProfilePage').then((m) => ({ default: m.ProfilePage })),
);
const AdminUsersPage = lazy(() =>
  import('@/features/users/pages/AdminUsersPage').then((m) => ({ default: m.AdminUsersPage })),
);

// Vai trò 2: Danh mục phòng khám (Nguyễn Minh Thông)
const DoctorsPage = lazy(() =>
  import('@/pages/DoctorsPage').then((m) => ({ default: m.DoctorsPage })),
);
const SpecialtiesPage = lazy(() =>
  import('@/pages/SpecialtiesPage').then((m) => ({ default: m.SpecialtiesPage })),
);
const ServicesPage = lazy(() =>
  import('@/pages/ServicesPage').then((m) => ({ default: m.ServicesPage })),
);
const NewsPage = lazy(() =>
  import('@/pages/NewsPage').then((m) => ({ default: m.NewsPage })),
);
const AboutPage = lazy(() =>
  import('@/pages/AboutPage').then((m) => ({ default: m.AboutPage })),
);
const AdminCatalogPage = lazy(() =>
  import('@/pages/AdminCatalogPage').then((m) => ({ default: m.AdminCatalogPage })),
);

// Vai trò 3: Lịch làm việc & Đặt lịch (Trần Thị Kim Quyên)
const BookAppointmentPage = lazy(() =>
  import('@/features/scheduling/pages/BookAppointmentPage').then((m) => ({
    default: m.BookAppointmentPage,
  })),
);
const MyAppointmentsPage = lazy(() =>
  import('@/features/scheduling/pages/MyAppointmentsPage').then((m) => ({
    default: m.MyAppointmentsPage,
  })),
);
const DoctorSchedulesPage = lazy(() =>
  import('@/features/scheduling/pages/DoctorSchedulesPage').then((m) => ({
    default: m.DoctorSchedulesPage,
  })),
);
const AdminAppointmentsPage = lazy(() =>
  import('@/features/scheduling/pages/AdminAppointmentsPage').then((m) => ({
    default: m.AdminAppointmentsPage,
  })),
);

// Vai trò 4: Hồ sơ khám & Phiếu QR (Trương Đang Quy)
const DoctorTodayPage = lazy(() =>
  import('@/features/medical-records/pages/DoctorTodayPage').then((m) => ({
    default: m.DoctorTodayPage,
  })),
);
const DoctorMedicalRecordPage = lazy(() =>
  import('@/features/medical-records/pages/DoctorMedicalRecordPage').then((m) => ({
    default: m.DoctorMedicalRecordPage,
  })),
);

function FullScreenLoader() {
  return (
    <div className="flex min-h-screen items-center justify-center bg-slate-50">
      <div className="flex items-center gap-3 rounded-2xl bg-white px-6 py-4 shadow-sm ring-1 ring-slate-200">
        <div className="h-5 w-5 animate-spin rounded-full border-2 border-teal-600 border-t-transparent" />
        <span className="text-sm font-medium text-slate-700">Đang khôi phục phiên làm việc...</span>
      </div>
    </div>
  );
}

function ProtectedShell() {
  const { user, isInitializing, logout } = useAuth();

  if (isInitializing) {
    return <FullScreenLoader />;
  }

  if (!user) {
    return <Navigate to="/login" replace />;
  }

  return <AppLayout user={user} onLogout={logout} />;
}

function PublicLoginRoute() {
  const { user, isInitializing } = useAuth();

  if (isInitializing) {
    return <FullScreenLoader />;
  }

  if (user) {
    return <Navigate to={user.role === 'ADMIN' ? '/admin/users' : '/profile'} replace />;
  }

  return <LoginPage />;
}

function RoleGuard({
  allowedRoles,
  children,
}: {
  allowedRoles: UserRole[];
  children: ReactNode;
}) {
  const { user } = useAuth();
  if (!user || !allowedRoles.includes(user.role)) {
    return (
      <div className="rounded-2xl border border-rose-200 bg-rose-50 p-6 text-rose-800">
        <h1 className="text-lg font-bold">Không có quyền truy cập</h1>
        <p className="mt-1 text-sm">
          Tài khoản của bạn không thuộc nhóm quyền được phép mở trang này.
        </p>
      </div>
    );
  }

  return <>{children}</>;
}

function ProfileRouteElement() {
  const { updateSessionUser } = useAuth();
  return <ProfilePage onProfileUpdated={updateSessionUser} />;
}

function AdminUsersRouteElement() {
  const { user } = useAuth();
  if (!user) return null;
  return (
    <RoleGuard allowedRoles={['ADMIN']}>
      <AdminUsersPage currentUserId={user.id} />
    </RoleGuard>
  );
}

export function AppRouter() {
  return (
    <Suspense fallback={<FullScreenLoader />}>
      <Routes>
        <Route path="/login" element={<PublicLoginRoute />} />

        <Route element={<ProtectedShell />}>
          <Route path="/profile" element={<ProfileRouteElement />} />
          <Route path="/admin/users" element={<AdminUsersRouteElement />} />

          {/* Vai trò 2: Danh mục phòng khám */}
          <Route path="/doctors" element={<DoctorsPage />} />
          <Route path="/specialties" element={<SpecialtiesPage />} />
          <Route path="/services" element={<ServicesPage />} />
          <Route path="/news" element={<NewsPage />} />
          <Route path="/about" element={<AboutPage />} />
          <Route
            path="/admin/catalog"
            element={
              <RoleGuard allowedRoles={['ADMIN']}>
                <AdminCatalogPage />
              </RoleGuard>
            }
          />

          {/* Vai trò 3: Lịch làm việc & Đặt lịch */}
          <Route
            path="/doctor/schedules"
            element={
              <RoleGuard allowedRoles={['DOCTOR', 'ADMIN']}>
                <DoctorSchedulesPage />
              </RoleGuard>
            }
          />
          <Route
            path="/appointments/book"
            element={
              <RoleGuard allowedRoles={['PATIENT']}>
                <BookAppointmentPage />
              </RoleGuard>
            }
          />
          <Route path="/booking" element={<Navigate to="/appointments/book" replace />} />
          <Route
            path="/appointments/my"
            element={
              <RoleGuard allowedRoles={['PATIENT']}>
                <MyAppointmentsPage />
              </RoleGuard>
            }
          />
          <Route path="/my-appointments" element={<Navigate to="/appointments/my" replace />} />
          <Route
            path="/admin/appointments"
            element={
              <RoleGuard allowedRoles={['ADMIN']}>
                <AdminAppointmentsPage />
              </RoleGuard>
            }
          />

          {/* Vai trò 4: Hồ sơ khám & Phiếu QR */}
          <Route
            path="/doctor/today"
            element={
              <RoleGuard allowedRoles={['DOCTOR']}>
                <DoctorTodayPage />
              </RoleGuard>
            }
          />
          <Route
            path="/doctor/records/:id"
            element={
              <RoleGuard allowedRoles={['DOCTOR']}>
                <DoctorMedicalRecordPage />
              </RoleGuard>
            }
          />
          <Route
            path="/doctor/today-appointments"
            element={<Navigate to="/doctor/today" replace />}
          />
          <Route
            path="/medical-records"
            element={
              <RoleGuard allowedRoles={['PATIENT', 'DOCTOR']}>
                <PlaceholderPage
                  title="Hồ sơ khám bệnh & Đơn thuốc"
                  ownerRole="Vai trò 4 · Trương Đang Quy"
                  milestone="M3"
                  description="Bác sĩ lập hồ sơ tại /doctor/today → /doctor/records/:id. Bệnh nhân xem hồ sơ qua Modal nhúng trong trang Lịch hẹn của tôi."
                />
              </RoleGuard>
            }
          />
        </Route>

        <Route path="/" element={<Navigate to="/profile" replace />} />
        <Route path="*" element={<Navigate to="/profile" replace />} />
      </Routes>
    </Suspense>
  );
}
