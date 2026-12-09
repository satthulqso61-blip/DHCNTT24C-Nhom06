import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  AlertCircle,
  CheckCircle2,
  Lock,
  RefreshCw,
  Search,
  Unlock,
  UserPlus,
  Users,
} from 'lucide-react';
import { Badge } from '@/components/Badge';
import { Button } from '@/components/Button';
import { Input } from '@/components/Input';
import { Select } from '@/components/Select';
import { toApiError } from '@/lib/errors';
import type { AdminUserSummaryDto, UserRole, UserStatus } from '@/types/auth';
import { userQueryKeys, usersApi, type GetUsersParams } from '../api/usersApi';
import { CreateDoctorModal } from '../components/CreateDoctorModal';

const PAGE_SIZE = 10;

interface AdminUsersPageProps {
  currentUserId: number;
}

const ROLE_LABELS: Record<UserRole, string> = {
  ADMIN: 'Quản trị viên',
  DOCTOR: 'Bác sĩ',
  PATIENT: 'Bệnh nhân',
};

const ROLE_TONES: Record<UserRole, 'amber' | 'sky' | 'teal'> = {
  ADMIN: 'amber',
  DOCTOR: 'sky',
  PATIENT: 'teal',
};

export function AdminUsersPage({ currentUserId }: AdminUsersPageProps) {
  const [searchInput, setSearchInput] = useState('');
  const [appliedSearch, setAppliedSearch] = useState('');
  const [roleFilter, setRoleFilter] = useState<UserRole | ''>('');
  const [statusFilter, setStatusFilter] = useState<UserStatus | ''>('');
  const [page, setPage] = useState(1);
  const [isCreateDoctorOpen, setIsCreateDoctorOpen] = useState(false);
  const [banner, setBanner] = useState<{ type: 'success' | 'error'; message: string } | null>(null);

  const queryClient = useQueryClient();

  const queryParams: GetUsersParams = {
    page,
    pageSize: PAGE_SIZE,
    role: roleFilter,
    status: statusFilter,
    search: appliedSearch,
  };

  const usersQuery = useQuery({
    queryKey: userQueryKeys.adminList(queryParams),
    queryFn: () => usersApi.getAdminUsers(queryParams),
  });

  const statusMutation = useMutation({
    mutationFn: ({ userId, nextStatus }: { userId: number; nextStatus: UserStatus }) =>
      usersApi.updateUserStatus(userId, {
        status: nextStatus,
        unlockBooking: nextStatus === 'ACTIVE',
      }),
    onSuccess: (updated) => {
      setBanner({
        type: 'success',
        message:
          updated.status === 'ACTIVE'
            ? `Đã mở khóa tài khoản ${updated.email}.`
            : `Đã khóa tài khoản ${updated.email}.`,
      });
      void queryClient.invalidateQueries({ queryKey: userQueryKeys.all });
    },
    onError: (error) => {
      const apiErr = toApiError(error);
      setBanner({ type: 'error', message: apiErr.message });
    },
  });

  const handleSearchSubmit = (event: React.FormEvent) => {
    event.preventDefault();
    setPage(1);
    setAppliedSearch(searchInput);
  };

  const handleToggleStatus = (target: AdminUserSummaryDto) => {
    setBanner(null);
    const nextStatus: UserStatus = target.status === 'ACTIVE' ? 'LOCKED' : 'ACTIVE';
    const actionLabel = nextStatus === 'LOCKED' ? 'khóa' : 'mở khóa';

    if (!window.confirm(`Bạn có chắc chắn muốn ${actionLabel} tài khoản "${target.email}"?`)) {
      return;
    }

    statusMutation.mutate({ userId: target.id, nextStatus });
  };

  const totalCount = usersQuery.data?.totalCount ?? 0;
  const totalPages = Math.max(1, Math.ceil(totalCount / PAGE_SIZE));

  return (
    <div className="space-y-6">
      {/* Tiêu đề trang */}
      <div className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
        <div>
          <h1 className="text-2xl font-bold text-slate-900">Quản lý người dùng</h1>
          <p className="mt-1 text-sm text-slate-500">
            Theo dõi danh sách tài khoản, kiểm soát trạng thái khóa và cấp tài khoản Bác sĩ mới.
          </p>
        </div>

        <Button
          onClick={() => setIsCreateDoctorOpen(true)}
          leftIcon={<UserPlus className="h-4 w-4" />}
        >
          Cấp tài khoản Bác sĩ
        </Button>
      </div>

      {banner ? (
        <div
          role="status"
          className={
            banner.type === 'success'
              ? 'flex items-center gap-2.5 rounded-xl border border-emerald-200 bg-emerald-50 px-4 py-3 text-sm text-emerald-800'
              : 'flex items-center gap-2.5 rounded-xl border border-rose-200 bg-rose-50 px-4 py-3 text-sm text-rose-800'
          }
        >
          {banner.type === 'success' ? (
            <CheckCircle2 className="h-4 w-4 shrink-0" />
          ) : (
            <AlertCircle className="h-4 w-4 shrink-0" />
          )}
          <span>{banner.message}</span>
        </div>
      ) : null}

      {/* Bộ lọc & Tìm kiếm */}
      <form
        onSubmit={handleSearchSubmit}
        className="grid grid-cols-1 gap-3 rounded-2xl bg-white p-4 shadow-xs ring-1 ring-slate-200 sm:grid-cols-12 sm:items-end"
      >
        <div className="sm:col-span-5">
          <Input
            label="Tìm kiếm"
            placeholder="Tên, email hoặc số điện thoại..."
            value={searchInput}
            onChange={(e) => setSearchInput(e.target.value)}
          />
        </div>

        <div className="sm:col-span-3">
          <Select
            label="Vai trò"
            value={roleFilter}
            onChange={(e) => {
              setRoleFilter(e.target.value as UserRole | '');
              setPage(1);
            }}
            options={[
              { value: '', label: 'Tất cả vai trò' },
              { value: 'PATIENT', label: 'Bệnh nhân' },
              { value: 'DOCTOR', label: 'Bác sĩ' },
              { value: 'ADMIN', label: 'Quản trị viên' },
            ]}
          />
        </div>

        <div className="sm:col-span-2">
          <Select
            label="Trạng thái"
            value={statusFilter}
            onChange={(e) => {
              setStatusFilter(e.target.value as UserStatus | '');
              setPage(1);
            }}
            options={[
              { value: '', label: 'Tất cả' },
              { value: 'ACTIVE', label: 'Hoạt động' },
              { value: 'LOCKED', label: 'Đã khóa' },
            ]}
          />
        </div>

        <div className="sm:col-span-2">
          <Button type="submit" className="w-full" leftIcon={<Search className="h-4 w-4" />}>
            Tìm kiếm
          </Button>
        </div>
      </form>

      {/* Bảng dữ liệu */}
      <div className="overflow-hidden rounded-2xl bg-white shadow-xs ring-1 ring-slate-200">
        {usersQuery.isLoading ? (
          <div className="space-y-3 p-6">
            <div className="h-10 animate-pulse rounded-lg bg-slate-100" />
            <div className="h-10 animate-pulse rounded-lg bg-slate-100" />
            <div className="h-10 animate-pulse rounded-lg bg-slate-100" />
          </div>
        ) : usersQuery.isError ? (
          <div className="p-8 text-center">
            <p className="font-semibold text-rose-700">Không thể tải danh sách người dùng</p>
            <p className="mt-1 text-sm text-slate-600">{toApiError(usersQuery.error).message}</p>
            <Button
              variant="outline"
              size="sm"
              className="mt-4"
              onClick={() => usersQuery.refetch()}
              leftIcon={<RefreshCw className="h-4 w-4" />}
            >
              Thử lại
            </Button>
          </div>
        ) : !usersQuery.data || usersQuery.data.items.length === 0 ? (
          <div className="p-12 text-center">
            <Users className="mx-auto h-10 w-10 text-slate-300" />
            <p className="mt-3 font-semibold text-slate-800">Không tìm thấy người dùng phù hợp</p>
            <p className="mt-1 text-sm text-slate-500">
              Thử thay đổi từ khóa tìm kiếm hoặc bộ lọc vai trò, trạng thái.
            </p>
          </div>
        ) : (
          <>
            <div className="overflow-x-auto">
              <table className="min-w-full divide-y divide-slate-200 text-left text-sm">
                <thead className="bg-slate-50 text-xs font-semibold text-slate-500 uppercase">
                  <tr>
                    <th className="px-5 py-3.5">Người dùng</th>
                    <th className="px-5 py-3.5">Điện thoại</th>
                    <th className="px-5 py-3.5">Vai trò</th>
                    <th className="px-5 py-3.5">Trạng thái</th>
                    <th className="px-5 py-3.5">Hủy muộn</th>
                    <th className="px-5 py-3.5 text-right">Thao tác</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100 bg-white">
                  {usersQuery.data.items.map((item) => {
                    const isSelf = item.id === currentUserId;
                    const isActive = item.status === 'ACTIVE';

                    return (
                      <tr key={item.id} className="hover:bg-slate-50/75">
                        <td className="px-5 py-3.5">
                          <p className="font-semibold text-slate-900">{item.fullName}</p>
                          <p className="text-xs text-slate-500">{item.email}</p>
                        </td>
                        <td className="px-5 py-3.5 text-slate-600">{item.phone ?? '—'}</td>
                        <td className="px-5 py-3.5">
                          <Badge tone={ROLE_TONES[item.role]}>{ROLE_LABELS[item.role]}</Badge>
                        </td>
                        <td className="px-5 py-3.5">
                          <div className="flex flex-col gap-1">
                            <Badge tone={isActive ? 'emerald' : 'rose'}>
                              {isActive ? 'ACTIVE' : 'LOCKED'}
                            </Badge>
                            {item.isBookingLocked && item.bookingLockedUntil ? (
                              <span className="text-[11px] font-medium text-amber-700">
                                Khóa đặt lịch đến{' '}
                                {new Date(item.bookingLockedUntil).toLocaleDateString('vi-VN')}
                              </span>
                            ) : null}
                          </div>
                        </td>
                        <td className="px-5 py-3.5 text-slate-700">{item.lateCancelCount}</td>
                        <td className="px-5 py-3.5 text-right">
                          <Button
                            size="sm"
                            variant={isActive ? 'outline' : 'primary'}
                            disabled={isSelf || statusMutation.isPending}
                            onClick={() => handleToggleStatus(item)}
                            title={
                              isSelf ? 'Không thể tự khóa tài khoản của chính mình' : undefined
                            }
                            leftIcon={
                              isActive ? (
                                <Lock className="h-3.5 w-3.5" />
                              ) : (
                                <Unlock className="h-3.5 w-3.5" />
                              )
                            }
                          >
                            {isActive ? 'Khóa tài khoản' : 'Mở khóa'}
                          </Button>
                        </td>
                      </tr>
                    );
                  })}
                </tbody>
              </table>
            </div>

            {/* Phân trang */}
            <div className="flex flex-col items-center justify-between gap-3 border-t border-slate-200 px-5 py-3.5 text-sm sm:flex-row">
              <p className="text-slate-600">
                Hiển thị <strong>{usersQuery.data.items.length}</strong> /{' '}
                <strong>{totalCount}</strong> người dùng (Trang {page}/{totalPages})
              </p>
              <div className="flex items-center gap-2">
                <Button
                  size="sm"
                  variant="outline"
                  disabled={page <= 1}
                  onClick={() => setPage((p) => Math.max(1, p - 1))}
                >
                  Trang trước
                </Button>
                <Button
                  size="sm"
                  variant="outline"
                  disabled={page >= totalPages}
                  onClick={() => setPage((p) => Math.min(totalPages, p + 1))}
                >
                  Trang sau
                </Button>
              </div>
            </div>
          </>
        )}
      </div>

      <CreateDoctorModal
        isOpen={isCreateDoctorOpen}
        onClose={() => setIsCreateDoctorOpen(false)}
        onSuccess={() => {
          setBanner({ type: 'success', message: 'Cấp tài khoản Bác sĩ mới thành công.' });
          void queryClient.invalidateQueries({ queryKey: userQueryKeys.all });
        }}
      />
    </div>
  );
}
