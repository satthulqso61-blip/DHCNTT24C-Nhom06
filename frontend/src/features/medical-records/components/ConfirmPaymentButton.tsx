import { useState } from 'react';
import { useMutation } from '@tanstack/react-query';
import { AlertCircle, BadgeCheck, CheckCircle2 } from 'lucide-react';
import { Badge } from '@/components/Badge';
import { Button } from '@/components/Button';
import { Input } from '@/components/Input';
import { Modal } from '@/components/Modal';
import { toApiError } from '@/lib/errors';
import {
  medicalRecordsApi,
  type PaymentConfirmationDto,
  type PaymentStatus,
} from '../api/medicalRecordsApi';

export interface ConfirmPaymentButtonProps {
  /** ID của lịch hẹn cần xác nhận thanh toán */
  appointmentId: number;
  /** Trạng thái thanh toán hiện tại của lịch hẹn */
  paymentStatus?: PaymentStatus;
  /** Vô hiệu hóa nút (ví dụ: lịch đã hủy) */
  disabled?: boolean;
  /** Callback gọi sau khi Admin xác nhận thanh toán thành công */
  onConfirmed?: (result: PaymentConfirmationDto) => void;
}

export function ConfirmPaymentButton({
  appointmentId,
  paymentStatus = 'Unpaid',
  disabled = false,
  onConfirmed,
}: ConfirmPaymentButtonProps) {
  const [isOpen, setIsOpen] = useState(false);
  const [note, setNote] = useState('');
  const [confirmedStatus, setConfirmedStatus] = useState<PaymentStatus | null>(null);

  const effectiveStatus = confirmedStatus ?? paymentStatus;

  const confirmMutation = useMutation({
    mutationFn: () => medicalRecordsApi.adminConfirmPayment(appointmentId, note),
    onSuccess: (data) => {
      setConfirmedStatus(data.paymentStatus);
      setIsOpen(false);
      setNote('');
      onConfirmed?.(data);
    },
  });

  if (effectiveStatus === 'Paid') {
    return (
      <Badge tone="emerald" className="gap-1">
        <CheckCircle2 className="h-3.5 w-3.5" />
        Đã thanh toán
      </Badge>
    );
  }

  if (effectiveStatus === 'Refunded') {
    return <Badge tone="slate">Đã hoàn tiền</Badge>;
  }

  return (
    <>
      <Button
        size="sm"
        variant="primary"
        disabled={disabled}
        leftIcon={<BadgeCheck className="h-4 w-4" />}
        onClick={() => {
          confirmMutation.reset();
          setIsOpen(true);
        }}
      >
        Xác nhận thanh toán
      </Button>

      <Modal
        isOpen={isOpen}
        onClose={() => setIsOpen(false)}
        title="Xác nhận thanh toán lịch hẹn"
        subtitle={`Lịch hẹn #${appointmentId} — đối chiếu chuyển khoản/thu ngân trước khi xác nhận.`}
      >
        <div className="space-y-4">
          {confirmMutation.error ? (
            <div className="flex items-start gap-2.5 rounded-xl border border-rose-200 bg-rose-50 p-3 text-sm text-rose-800">
              <AlertCircle className="mt-0.5 h-4 w-4 shrink-0 text-rose-600" />
              <span>{toApiError(confirmMutation.error).message}</span>
            </div>
          ) : null}

          <Input
            label="Ghi chú đối soát (tùy chọn)"
            placeholder="Ví dụ: Đã nhận CK Vietcombank lúc 09:15"
            value={note}
            onChange={(e) => setNote(e.target.value)}
            maxLength={500}
          />

          <div className="flex justify-end gap-2 pt-2">
            <Button variant="outline" onClick={() => setIsOpen(false)}>
              Hủy
            </Button>
            <Button
              isLoading={confirmMutation.isPending}
              leftIcon={<BadgeCheck className="h-4 w-4" />}
              onClick={() => confirmMutation.mutate()}
            >
              Xác nhận đã thu tiền
            </Button>
          </div>
        </div>
      </Modal>
    </>
  );
}
