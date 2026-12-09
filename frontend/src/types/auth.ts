export type UserRole = 'PATIENT' | 'DOCTOR' | 'ADMIN';
export type UserStatus = 'ACTIVE' | 'LOCKED';
export type Gender = 'MALE' | 'FEMALE' | 'OTHER';

export interface DoctorProfileDto {
  id: number;
  userId: number;
  specialtyId: number;
  degree: string;
  experienceYears: number;
  bio: string | null;
}

export interface UserProfileDto {
  id: number;
  fullName: string;
  email: string;
  phone: string | null;
  avatarUrl: string | null;
  address: string | null;
  gender: Gender | null;
  dateOfBirth: string | null;
  role: UserRole;
  status: UserStatus;
  lateCancelCount: number;
  bookingLockedUntil: string | null;
  isBookingLocked: boolean;
  createdAt: string;
  doctorProfile: DoctorProfileDto | null;
}

export interface AdminUserSummaryDto {
  id: number;
  fullName: string;
  email: string;
  phone: string | null;
  role: UserRole;
  status: UserStatus;
  lateCancelCount: number;
  bookingLockedUntil: string | null;
  isBookingLocked: boolean;
  createdAt: string;
}

export interface AuthResponse {
  accessToken: string;
  expiresAtUtc: string;
  refreshToken: string;
  user: UserProfileDto;
}

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
}
