import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { QRCodeSVG } from 'qrcode.react';
import { AlertCircle, Check, Copy, RefreshCw, ShieldCheck } from 'lucide-react';
import { Badge } from '@/components/Badge';
import { Button } from '@/components/Button';
import { Modal } from '@/components/Modal';
import { toApiError } from '@/lib/errors';
import { medicalRecordsApi, type QrTicketDto } from '../api/medicalRecordsApi';

export interface QrTicketModalProps {
  /** ID của lịch hẹn cần hiển thị phiếu QR */
  appointmentId: number;
  isOpen: boolean;
  onClose: () => void;
  /** Callback tùy chọn khi tái cấp mã QR thành công */
  onTicketIssued?: (ticket: QrTicketDto) => void;
}

function formatDateTime(iso: string): string {
  const date = new Date(iso);
  if (Number.isNaN(date.getTime())) return iso;
  return date.toLocaleString('vi-VN', {
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
  });
}

function formatDateOnly(dateStr: string): string {
  const parts = dateStr.split('-');
  if (parts.length !== 3) return dateStr;
  return `${parts[2]}/${parts[1]}/${parts[0]}`;
}

export function QrTicketModal({
  appointmentId,
  isOpen,
  onClose,
  onTicketIssued,
}: QrTicketModalProps) {
  const queryClient = useQueryClient();
  const [copied, setCopied] = useState(false);

  const ticketQuery = useQuery({
    queryKey: ['qr-ticket', appointmentId],
    queryFn: async () => {
      const ticket = await medicalRecordsApi.getQrTicket(appointmentId);
      onTicketIssued?.(ticket);
      return ticket;
    },
    enabled: isOpen && appointmentId > 0,
    retry: false,
    staleTime: 0,
  });

  const reissueMutation = useMutation({
    mutationFn: () => medicalRecordsApi.reissueQrTicket(appointmentId),
    onSuccess: (ticket) => {
      queryClient.setQueryData(['qr-ticket', appointmentId], ticket);
      onTicketIssued?.(ticket);
    },
  });

  const ticket = ticketQuery.data ?? reissueMutation.data;
  const error = reissueMutation.error ?? ticketQuery.error;
  const isLoading = ticketQuery.isLoading || reissueMutation.isPending;

  const handleCopyPayload = async () => {
    if (!ticket?.qrPayload) return;
    try {
      await navigator.clipboard.writeText(ticket.qrPayload);
      setCopied(true);
      window.setTimeout(() => setCopied(false), 2000);
    } catch {
      // Clipboard API có thể bị chặn ở một số môi trường http
    }
  };

  return (
    <Modal
      isOpen={isOpen}
      onClose={onClose}
      title="Phiếu QR Check-in"
      subtitle="Xuất trình mã này tại quầy lễ tân hoặc cho bác sĩ trong đúng ngày khám."
    >
      {isLoading ? (
        <div className="flex flex-col items-center justify-center gap-3 py-10">
          <div className="h-8 w-8 animate-spin rounded-full border-2 border-teal-600 border-t-transparent" />
          <p className="text-sm text-slate-600">Đang tạo phiếu QR an toàn...</p>
        </div>
      ) : error ? (
        <div className="space-y-4">
          <div className="flex items-start gap-3 rounded-xl border border-rose-200 bg-rose-50 p-4 text-rose-800">
            <AlertCircle className="mt-0.5 h-5 w-5 shrink-0 text-rose-600" />
            <div className="text-sm">
              <p className="font-semibold">Không thể tải phiếu QR</p>
              <p className="mt-1">{toApiError(error).message}</p>
            </div>
          </div>
          <div className="flex justify-end gap-2">
            <Button variant="outline" onClick={onClose}>
              Đóng
            </Button>
            <Button onClick={() => void ticketQuery.refetch()}>Thử lại</Button>
          </div>
        </div>
      ) : ticket ? (
        <div className="space-y-5">
          <div className="flex flex-col items-center rounded-2xl border border-slate-200 bg-slate-50/70 p-6">
            <div className="rounded-2xl bg-white p-4 shadow-sm ring-1 ring-slate-200">
              <QRCodeSVG
                value={ticket.qrPayload}
                size={220}
                level="M"
                includeMargin={false}
              />
            </div>

            <div className="mt-4 flex flex-wrap items-center justify-center gap-2">
              <Badge tone="teal">{ticket.appointmentCode}</Badge>
              <Badge tone="emerald">Ngày khám: {formatDateOnly(ticket.appointmentDate)}</Badge>
              <Badge tone="sky">Hiệu lực 1 lần</Badge>
            </div>

            <div className="mt-4 w-full rounded-xl bg-white p-3 ring-1 ring-slate-200">
              <p className="text-[11px] font-semibold tracking-wider text-slate-400 uppercase">
                Mã xác thực QR (chỉ dùng nội bộ để đối chiếu)
              </p>
              <div className="mt-1 flex items-center gap-2">
                <code className="min-w-0 flex-1 truncate text-xs text-slate-700">
                  {ticket.qrPayload}
                </code>
                <Button
                  size="sm"
                  variant="ghost"
                  onClick={() => void handleCopyPayload()}
                  leftIcon={
                    copied ? (
                      <Check className="h-3.5 w-3.5 text-emerald-600" />
                    ) : (
                      <Copy className="h-3.5 w-3.5" />
                    )
                  }
                >
                  {copied ? 'Đã sao chép' : 'Sao chép'}
                </Button>
              </div>
            </div>
          </div>

          <div className="grid gap-3 rounded-xl border border-slate-200 bg-white p-4 text-sm sm:grid-cols-2">
            <div>
              <p className="text-xs text-slate-500">Hiệu lực từ</p>
              <p className="font-medium text-slate-900">{formatDateTime(ticket.validFromUtc)}</p>
            </div>
            <div>
              <p className="text-xs text-slate-500">Hết hạn lúc</p>
              <p className="font-medium text-slate-900">{formatDateTime(ticket.expiresAtUtc)}</p>
            </div>
          </div>

          <div className="flex items-start gap-2.5 rounded-xl bg-teal-50 px-4 py-3 text-xs text-teal-800 ring-1 ring-teal-600/15">
            <ShieldCheck className="mt-0.5 h-4 w-4 shrink-0 text-teal-600" />
            <p>
              Mã QR chỉ chứa token ngẫu nhiên (không lộ thông tin cá nhân) và chỉ dùng{' '}
              <strong>một lần duy nhất</strong> trong đúng ngày khám. Nếu bạn cấp lại mã mới, mã
              cũ sẽ tự động bị vô hiệu.
            </p>
          </div>

          <div className="flex flex-wrap items-center justify-end gap-2 pt-1">
            <Button
              variant="outline"
              isLoading={reissueMutation.isPending}
              leftIcon={<RefreshCw className="h-4 w-4" />}
              onClick={() => reissueMutation.mutate()}
            >
              Cấp lại mã QR
            </Button>
            <Button onClick={onClose}>Đóng</Button>
          </div>
        </div>
      ) : null}
    </Modal>
  );
}
