import axios from 'axios';

export interface ProblemDetailsPayload {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  code?: string;
  traceId?: string;
  errors?: Record<string, string[]>;
}

export class ApiError extends Error {
  public readonly status: number;
  public readonly code: string;
  public readonly fieldErrors: Record<string, string[]>;
  public readonly traceId?: string;

  constructor(
    message: string,
    status: number,
    code = 'unknown_error',
    fieldErrors: Record<string, string[]> = {},
    traceId?: string,
  ) {
    super(message);
    this.name = 'ApiError';
    this.status = status;
    this.code = code;
    this.fieldErrors = fieldErrors;
    this.traceId = traceId;
  }
}

const VIETNAMESE_ERROR_MESSAGES: Record<string, string> = {
  'auth.invalid_credentials': 'Email hoặc mật khẩu không chính xác.',
  'auth.account_locked': 'Tài khoản của bạn đã bị quản trị viên khóa.',
  'auth.email_already_exists': 'Email này đã được đăng ký trong hệ thống.',
  'auth.refresh_token_missing': 'Phiên đăng nhập đã hết hạn, vui lòng đăng nhập lại.',
  'auth.refresh_token_invalid': 'Phiên đăng nhập không hợp lệ.',
  'auth.refresh_token_reused': 'Phát hiện phiên bất thường, vui lòng đăng nhập lại.',
  'auth.refresh_token_expired': 'Phiên đăng nhập đã hết hạn, vui lòng đăng nhập lại.',
  'auth.forbidden': 'Bạn không có quyền thực hiện thao tác này.',
  'user.not_found': 'Không tìm thấy thông tin người dùng.',
  'user.email_already_exists': 'Email này đã tồn tại trong hệ thống.',
  'user.invalid_current_password': 'Mật khẩu hiện tại không đúng.',
  'user.cannot_lock_self': 'Quản trị viên không thể tự khóa tài khoản của chính mình.',
  'validation.failed': 'Dữ liệu nhập chưa hợp lệ, vui lòng kiểm tra lại.',
  'booking.user_locked': 'Tài khoản đang bị tạm khóa quyền đặt lịch do hủy muộn quá số lần quy định.',
};

export function toApiError(error: unknown): ApiError {
  if (error instanceof ApiError) {
    return error;
  }

  if (axios.isAxiosError<ProblemDetailsPayload>(error)) {
    const status = error.response?.status ?? 0;
    const data = error.response?.data;
    const code = data?.code ?? (status === 0 ? 'network_error' : `http_${status}`);
    const translated = VIETNAMESE_ERROR_MESSAGES[code];
    const message =
      translated ??
      data?.detail ??
      data?.title ??
      (status === 0
        ? 'Không thể kết nối tới máy chủ API. Vui lòng kiểm tra Backend.'
        : 'Đã xảy ra lỗi khi xử lý yêu cầu.');

    return new ApiError(message, status, code, data?.errors ?? {}, data?.traceId);
  }

  if (error instanceof Error) {
    return new ApiError(error.message, 0);
  }

  return new ApiError('Đã xảy ra lỗi không xác định.', 0);
}
