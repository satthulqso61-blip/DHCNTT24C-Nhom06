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
          <Route
            path="/specialties"
            element={
              <PlaceholderPage
                title="Danh mục Chuyên khoa"
                ownerRole="Vai trò 2 · Nguyễn Minh Thông"
                milestone="M1-M2"
                description="Trang quản lý và tra cứu danh mục chuyên khoa đang chờ tích hợp Backend của Vai trò 2."
              />
            }
          />
          <Route
            path="/services"
            element={
              <PlaceholderPage
                title="Danh mục Dịch vụ khám"
                ownerRole="Vai trò 2 · Nguyễn Minh Thông"
                milestone="M1-M2"
                description="Trang quản lý và bảng giá dịch vụ khám đang chờ tích hợp Backend của Vai trò 2."
              />
            }
          />
          <Route
            path="/news"
            element={
              <PlaceholderPage
                title="Tin tức & Cẩm nang y tế"
                ownerRole="Vai trò 2 · Nguyễn Minh Thông"
                milestone="M1-M2"
                description="Khu vực hiển thị bài viết và thông báo phòng khám đang chờ hoàn thiện ở phân hệ Vai trò 2."
              />
            }
          />

          {/* Vai trò 3: Lịch làm việc & Đặt lịch */}
          <Route
            path="/doctor/schedules"
            element={
              <RoleGuard allowedRoles={['DOCTOR', 'ADMIN']}>
                <PlaceholderPage
                  title="Quản lý Lịch làm việc Bác sĩ"
                  ownerRole="Vai trò 3 · Trần Thị Kim Quyên"
                  milestone="M2"
                  description="Tạo ca khám, sinh tự động ScheduleSlots và khóa/mở khung giờ sẽ được phát triển ở Giai đoạn M2."
                />
              </RoleGuard>
            }
          />
          <Route
            path="/appointments/book"
            element={
              <RoleGuard allowedRoles={['PATIENT']}>
                <PlaceholderPage
                  title="Đặt lịch khám bệnh"
                  ownerRole="Vai trò 3 · Trần Thị Kim Quyên"
                  milestone="M2"
                  description="Chọn bác sĩ, khung giờ trống (chống double-booking) và xác nhận đặt lịch sẽ được phát triển ở Giai đoạn M2."
                />
              </RoleGuard>
            }
          />
          <Route
            path="/appointments/my"
            element={
              <RoleGuard allowedRoles={['PATIENT']}>
                <PlaceholderPage
                  title="Lịch hẹn của tôi"
                  ownerRole="Vai trò 3 · Trần Thị Kim Quyên"
                  milestone="M2"
                  description="Xem danh sách lịch hẹn, đổi lịch, hủy lịch (kèm cảnh báo hủy muộn) sẽ được phát triển ở Giai đoạn M2."
                />
              </RoleGuard>
            }
          />

          {/* Vai trò 4: Hồ sơ khám & Phiếu QR */}
          <Route
            path="/doctor/today-appointments"
            element={
              <RoleGuard allowedRoles={['DOCTOR']}>
                <PlaceholderPage
                  title="Khám bệnh hôm nay"
                  ownerRole="Vai trò 4 · Trương Đang Quy"
                  milestone="M3"
                  description="Hàng đợi bệnh nhân đã check-in QR trong ngày sẽ được phát triển ở Giai đoạn M3."
                />
              </RoleGuard>
            }
          />
          <Route
            path="/medical-records"
            element={
              <RoleGuard allowedRoles={['PATIENT', 'DOCTOR']}>
                <PlaceholderPage
                  title="Hồ sơ khám bệnh & Đơn thuốc"
                  ownerRole="Vai trò 4 · Trương Đang Quy"
                  milestone="M3"
                  description="Lập hồ sơ khám, kê đơn, chốt Finalize và tra cứu lịch sử bệnh án sẽ được phát triển ở Giai đoạn M3."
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
