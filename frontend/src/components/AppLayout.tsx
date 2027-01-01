import { useState, type ReactNode } from 'react';
import { NavLink, Outlet } from 'react-router-dom';
import {
  Activity,
  BriefcaseMedical,
  CalendarCheck,
  CalendarClock,
  ClipboardList,
  FileHeart,
  LogOut,
  Menu,
  Newspaper,
  Stethoscope,
  UserCog,
  Users,
  X,
} from 'lucide-react';
import { cn } from '@/lib/cn';
import type { UserProfileDto, UserRole } from '@/types/auth';
import { Badge } from './Badge';
import { Button } from './Button';

interface NavItem {
  to: string;
  label: string;
  icon: ReactNode;
  roles?: UserRole[];
  badge?: string;
}

interface NavGroup {
  title: string;
  items: NavItem[];
}

const ROLE_LABELS: Record<UserRole, string> = {
  ADMIN: 'Quản trị viên',
  DOCTOR: 'Bác sĩ',
  PATIENT: 'Bệnh nhân',
};

const ROLE_BADGE_TONE: Record<UserRole, 'teal' | 'sky' | 'amber'> = {
  ADMIN: 'amber',
  DOCTOR: 'sky',
  PATIENT: 'teal',
};

const NAV_GROUPS: NavGroup[] = [
  {
    title: 'Tài khoản & Quản trị (Vai trò 1)',
    items: [
      {
        to: '/profile',
        label: 'Hồ sơ cá nhân',
        icon: <UserCog className="h-4 w-4" />,
      },
      {
        to: '/admin/users',
        label: 'Quản lý người dùng',
        icon: <Users className="h-4 w-4" />,
        roles: ['ADMIN'],
      },
    ],
  },
  {
    title: 'Danh mục phòng khám (Vai trò 2)',
    items: [
      {
        to: '/specialties',
        label: 'Chuyên khoa',
        icon: <Stethoscope className="h-4 w-4" />,
        badge: 'M1-M2',
      },
      {
        to: '/services',
        label: 'Dịch vụ',
        icon: <BriefcaseMedical className="h-4 w-4" />,
        badge: 'M1-M2',
      },
      {
        to: '/news',
        label: 'Tin tức',
        icon: <Newspaper className="h-4 w-4" />,
        badge: 'M1-M2',
      },
    ],
  },
  {
    title: 'Lịch & Đặt khám (Vai trò 3)',
    items: [
      {
        to: '/doctor/schedules',
        label: 'Lịch làm việc',
        icon: <CalendarClock className="h-4 w-4" />,
        roles: ['DOCTOR', 'ADMIN'],
      },
      {
        to: '/appointments/book',
        label: 'Đặt lịch khám',
        icon: <CalendarCheck className="h-4 w-4" />,
        roles: ['PATIENT'],
      },
      {
        to: '/appointments/my',
        label: 'Lịch hẹn của tôi',
        icon: <ClipboardList className="h-4 w-4" />,
        roles: ['PATIENT'],
      },
      {
        to: '/admin/appointments',
        label: 'Quản lý lịch hẹn',
        icon: <ClipboardList className="h-4 w-4" />,
        roles: ['ADMIN'],
      },
    ],
  },
  {
    title: 'Khám bệnh & Hồ sơ (Vai trò 4)',
    items: [
      {
        to: '/doctor/today',
        label: 'Khám bệnh hôm nay',
        icon: <Activity className="h-4 w-4" />,
        roles: ['DOCTOR'],
        badge: 'M3',
      },
      {
        to: '/medical-records',
        label: 'Hồ sơ khám bệnh',
        icon: <FileHeart className="h-4 w-4" />,
        roles: ['PATIENT', 'DOCTOR'],
        badge: 'M3',
      },
    ],
  },
];

interface AppLayoutProps {
  user: UserProfileDto;
  onLogout: () => Promise<void>;
}

export function AppLayout({ user, onLogout }: AppLayoutProps) {
  const [isMobileSidebarOpen, setIsMobileSidebarOpen] = useState(false);
  const [isLoggingOut, setIsLoggingOut] = useState(false);

  const handleLogout = async () => {
    setIsLoggingOut(true);
    try {
      await onLogout();
    } finally {
      setIsLoggingOut(false);
    }
  };

  const renderNavigation = () => (
    <nav className="flex-1 space-y-6 overflow-y-auto px-3 py-5" aria-label="Điều hướng chính">
      {NAV_GROUPS.map((group) => {
        const visibleItems = group.items.filter(
          (item) => !item.roles || item.roles.includes(user.role),
        );
        if (visibleItems.length === 0) {
          return null;
        }

        return (
          <div key={group.title}>
            <p className="mb-2 px-3 text-[11px] font-semibold tracking-wider text-slate-400 uppercase">
              {group.title}
            </p>
            <ul className="space-y-1">
              {visibleItems.map((item) => (
                <li key={item.to}>
                  <NavLink
                    to={item.to}
                    onClick={() => setIsMobileSidebarOpen(false)}
                    className={({ isActive }) =>
                      cn(
                        'flex items-center justify-between rounded-lg px-3 py-2 text-sm font-medium transition-colors',
                        isActive
                          ? 'bg-teal-50 text-teal-700 ring-1 ring-teal-600/15'
                          : 'text-slate-600 hover:bg-slate-100 hover:text-slate-900',
                      )
                    }
                  >
                    <span className="flex items-center gap-2.5">
                      {item.icon}
                      {item.label}
                    </span>
                    {item.badge ? (
                      <span className="rounded bg-slate-100 px-1.5 py-0.5 text-[10px] font-semibold text-slate-500">
                        {item.badge}
                      </span>
                    ) : null}
                  </NavLink>
                </li>
              ))}
            </ul>
          </div>
        );
      })}
    </nav>
  );

  return (
    <div className="flex min-h-screen bg-slate-50">
      {/* Sidebar Desktop */}
      <aside className="hidden w-72 shrink-0 flex-col border-r border-slate-200 bg-white lg:flex">
        <div className="flex h-16 items-center gap-3 border-b border-slate-200 px-5">
          <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-teal-600 text-white shadow-sm">
            <Stethoscope className="h-5 w-5" />
          </div>
          <div>
            <p className="text-base font-bold tracking-tight text-slate-900">ClinicHub</p>
            <p className="text-xs text-slate-500">Hệ thống đặt lịch khám</p>
          </div>
        </div>
        {renderNavigation()}
        <div className="border-t border-slate-200 p-4 text-xs text-slate-500">
          <p className="font-medium text-slate-700">Phiên làm việc an toàn</p>
          <p className="mt-0.5">JWT Bearer + Auto Refresh Token</p>
        </div>
      </aside>

      {/* Sidebar Mobile Drawer */}
      {isMobileSidebarOpen ? (
        <div className="fixed inset-0 z-50 flex lg:hidden">
          <div
            className="fixed inset-0 bg-slate-900/50"
            onClick={() => setIsMobileSidebarOpen(false)}
            aria-hidden="true"
          />
          <aside className="relative z-10 flex w-72 max-w-[85vw] flex-col bg-white shadow-xl">
            <div className="flex h-16 items-center justify-between border-b border-slate-200 px-4">
              <div className="flex items-center gap-2.5">
                <div className="flex h-8 w-8 items-center justify-center rounded-lg bg-teal-600 text-white">
                  <Stethoscope className="h-4 w-4" />
                </div>
                <span className="font-bold text-slate-900">ClinicHub</span>
              </div>
              <button
                type="button"
                onClick={() => setIsMobileSidebarOpen(false)}
                aria-label="Đóng thanh điều hướng"
                className="rounded-lg p-1.5 text-slate-500 hover:bg-slate-100"
              >
                <X className="h-5 w-5" />
              </button>
            </div>
            {renderNavigation()}
          </aside>
        </div>
      ) : null}

      {/* Nội dung chính */}
      <div className="flex min-w-0 flex-1 flex-col">
        <header className="sticky top-0 z-30 flex h-16 items-center justify-between border-b border-slate-200 bg-white/95 px-4 backdrop-blur-sm sm:px-6">
          <div className="flex items-center gap-3">
            <button
              type="button"
              onClick={() => setIsMobileSidebarOpen(true)}
              aria-label="Mở menu điều hướng"
              className="rounded-lg p-2 text-slate-600 hover:bg-slate-100 lg:hidden"
            >
              <Menu className="h-5 w-5" />
            </button>
            <div className="hidden sm:block">
              <p className="text-sm font-semibold text-slate-800">Cổng thông tin y tế ClinicHub</p>
              <p className="text-xs text-slate-500">Chăm sóc sức khỏe chủ động &amp; minh bạch</p>
            </div>
          </div>

          <div className="flex items-center gap-3 sm:gap-4">
            <div className="flex items-center gap-2.5 rounded-xl bg-slate-50 px-3 py-1.5 ring-1 ring-slate-200">
              <div className="flex h-8 w-8 items-center justify-center rounded-full bg-teal-600 text-xs font-bold text-white">
                {user.fullName.charAt(0).toUpperCase()}
              </div>
              <div className="text-left">
                <p className="max-w-[140px] truncate text-sm font-semibold text-slate-900 sm:max-w-[200px]">
                  {user.fullName}
                </p>
                <div className="flex items-center gap-1.5">
                  <Badge tone={ROLE_BADGE_TONE[user.role]}>{ROLE_LABELS[user.role]}</Badge>
                </div>
              </div>
            </div>

            <Button
              variant="outline"
              size="sm"
              isLoading={isLoggingOut}
              onClick={handleLogout}
              leftIcon={<LogOut className="h-4 w-4" />}
            >
              <span className="hidden sm:inline">Đăng xuất</span>
            </Button>
          </div>
        </header>

        <main className="flex-1 p-4 sm:p-6 lg:p-8">
          <div className="mx-auto max-w-6xl">
            <Outlet />
          </div>
        </main>
      </div>
    </div>
  );
}
