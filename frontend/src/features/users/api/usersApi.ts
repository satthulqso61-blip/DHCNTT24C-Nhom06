import { http } from '@/lib/http';
import type {
  AdminUserSummaryDto,
  Gender,
  PagedResult,
  UserProfileDto,
  UserRole,
  UserStatus,
} from '@/types/auth';

export interface UpdateMyProfilePayload {
  fullName: string;
  phone?: string | null;
  avatarUrl?: string | null;
  address?: string | null;
  gender?: Gender | null;
  dateOfBirth?: string | null;
}

export interface ChangePasswordPayload {
  currentPassword: string;
  newPassword: string;
}

export interface CreateDoctorPayload {
  fullName: string;
  email: string;
  password: string;
  phone?: string | null;
  address?: string | null;
  gender?: Gender | null;
  dateOfBirth?: string | null;
  specialtyId: number;
  degree: string;
  experienceYears: number;
  bio?: string | null;
}

export interface GetUsersParams {
  page: number;
  pageSize: number;
  role?: UserRole | '';
  status?: UserStatus | '';
  search?: string;
}

export interface UpdateUserStatusPayload {
  status: UserStatus;
  unlockBooking: boolean;
}

export const userQueryKeys = {
  all: ['users'] as const,
  me: () => [...userQueryKeys.all, 'me'] as const,
  adminList: (params: GetUsersParams) => [...userQueryKeys.all, 'admin-list', params] as const,
};

export const usersApi = {
  async getMyProfile(): Promise<UserProfileDto> {
    const response = await http.get<UserProfileDto>('/api/users/me');
    return response.data;
  },

  async updateMyProfile(payload: UpdateMyProfilePayload): Promise<UserProfileDto> {
    const response = await http.put<UserProfileDto>('/api/users/me', payload);
    return response.data;
  },

  async changePassword(payload: ChangePasswordPayload): Promise<void> {
    await http.put('/api/users/me/password', payload);
  },

  async getAdminUsers(params: GetUsersParams): Promise<PagedResult<AdminUserSummaryDto>> {
    const response = await http.get<PagedResult<AdminUserSummaryDto>>('/api/admin/users', {
      params: {
        page: params.page,
        pageSize: params.pageSize,
        role: params.role || undefined,
        status: params.status || undefined,
        search: params.search?.trim() || undefined,
      },
    });
    return response.data;
  },

  async updateUserStatus(
    userId: number,
    payload: UpdateUserStatusPayload,
  ): Promise<AdminUserSummaryDto> {
    const response = await http.patch<AdminUserSummaryDto>(
      `/api/admin/users/${userId}/status`,
      payload,
    );
    return response.data;
  },

  async createDoctor(payload: CreateDoctorPayload): Promise<UserProfileDto> {
    const response = await http.post<UserProfileDto>('/api/admin/doctors', payload);
    return response.data;
  },
};
