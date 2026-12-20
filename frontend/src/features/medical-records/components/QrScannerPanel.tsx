import { useEffect, useId, useRef, useState } from 'react';
import { Html5Qrcode } from 'html5-qrcode';
import {
  AlertCircle,
  Camera,
  CameraOff,
  CheckCircle2,
  QrCode,
  Search,
  UserCheck,
} from 'lucide-react';
import { Badge } from '@/components/Badge';
import { Button } from '@/components/Button';
import { Input } from '@/components/Input';
import { toApiError } from '@/lib/errors';
import {
  medicalRecordsApi,
  type CheckInResultDto,
  type QrVerificationDto,
} from '../api/medicalRecordsApi';

interface QrScannerPanelProps {
  onCheckedIn: (result: CheckInResultDto) => void;
}

export function QrScannerPanel({ onCheckedIn }: QrScannerPanelProps) {
  const scannerElementId = useId().replace(/:/g, '');
  const scannerRef = useRef<Html5Qrcode | null>(null);

  const [isScanning, setIsScanning] = useState(false);
  const [cameraError, setCameraError] = useState<string | null>(null);
  const [qrInput, setQrInput] = useState('');
  const [isVerifying, setIsVerifying] = useState(false);
  const [isConfirming, setIsConfirming] = useState(false);
  const [verification, setVerification] = useState<QrVerificationDto | null>(null);
  const [checkInSuccess, setCheckInSuccess] = useState<CheckInResultDto | null>(null);
  const [actionError, setActionError] = useState<string | null>(null);

  const stopCamera = async () => {
    const instance = scannerRef.current;
    if (!instance) return;
    try {
      if (instance.isScanning) {
        await instance.stop();
      }
      await instance.clear();
    } catch {
      // Bỏ qua lỗi khi đóng camera đã ngừng trước đó
    } finally {
      scannerRef.current = null;
      setIsScanning(false);
    }
  };

  useEffect(() => {
    return () => {
      void stopCamera();
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  const handleVerifyPayload = async (rawPayload: string) => {
    const trimmed = rawPayload.trim();
    if (!trimmed) {
      setActionError('Vui lòng nhập hoặc quét mã QR.');
      return;
    }

    setActionError(null);
    setCheckInSuccess(null);
    setVerification(null);
    setIsVerifying(true);
    try {
      const result = await medicalRecordsApi.verifyQrCheckIn(trimmed);
      setVerification(result);
    } catch (err) {
      setActionError(toApiError(err).message);
    } finally {
      setIsVerifying(false);
    }
  };

  const handleConfirmCheckIn = async () => {
    const trimmed = qrInput.trim();
    if (!trimmed) return;

    setActionError(null);
    setIsConfirming(true);
    try {
      const result = await medicalRecordsApi.confirmQrCheckIn(trimmed);
      setCheckInSuccess(result);
      setVerification(null);
      setQrInput('');
      onCheckedIn(result);
    } catch (err) {
      setActionError(toApiError(err).message);
    } finally {
      setIsConfirming(false);
    }
  };

  const startCamera = async () => {
    setCameraError(null);
    setActionError(null);
    try {
      const scanner = new Html5Qrcode(scannerElementId);
      scannerRef.current = scanner;
      setIsScanning(true);

      await scanner.start(
        { facingMode: 'environment' },
        { fps: 10, qrbox: { width: 220, height: 220 } },
        (decodedText) => {
          setQrInput(decodedText);
          void stopCamera().then(() => handleVerifyPayload(decodedText));
        },
        () => {
          // Bỏ qua lỗi từng frame chưa nhận diện được QR
        },
      );
    } catch {
      scannerRef.current = null;
      setIsScanning(false);
      setCameraError(
        'Không thể mở camera. Vui lòng cấp quyền truy cập camera hoặc dùng ô nhập mã kiểm thử bên dưới.',
      );
    }
  };

  return (
    <section className="rounded-2xl border border-slate-200 bg-white p-5 shadow-sm">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div className="flex items-center gap-2.5">
          <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-teal-50 text-teal-600">
            <QrCode className="h-5 w-5" />
          </div>
          <div>
            <h2 className="text-base font-semibold text-slate-900">Quét QR Check-in</h2>
            <p className="text-xs text-slate-500">
              Hệ thống kiểm tra đúng ngày khám và chỉ cho phép check-in 1 lần.
            </p>
          </div>
        </div>

        {isScanning ? (
          <Button
            variant="danger"
            size="sm"
            leftIcon={<CameraOff className="h-4 w-4" />}
            onClick={() => void stopCamera()}
          >
            Tắt camera
          </Button>
        ) : (
          <Button
            variant="primary"
            size="sm"
            leftIcon={<Camera className="h-4 w-4" />}
            onClick={() => void startCamera()}
          >
            Bật camera quét QR
          </Button>
        )}
      </div>

      {/* Camera viewport */}
      <div
        className={`mt-4 overflow-hidden rounded-xl border border-dashed border-slate-300 bg-slate-50 transition-all ${
          isScanning ? 'block' : 'hidden'
        }`}
      >
        <div id={scannerElementId} className="mx-auto w-full max-w-sm" />
      </div>

      {cameraError ? (
        <div className="mt-3 flex items-start gap-2 rounded-xl border border-amber-200 bg-amber-50 p-3 text-xs text-amber-800">
          <AlertCircle className="mt-0.5 h-4 w-4 shrink-0 text-amber-600" />
          <span>{cameraError}</span>
        </div>
      ) : null}

      {/* Manual test input */}
      <form
        className="mt-4 flex flex-col gap-3 sm:flex-row sm:items-end"
        onSubmit={(e) => {
          e.preventDefault();
          void handleVerifyPayload(qrInput);
        }}
      >
        <div className="flex-1">
          <Input
            label="Hoặc nhập mã QR để kiểm thử"
            placeholder="CH1:..."
            value={qrInput}
            onChange={(e) => setQrInput(e.target.value)}
          />
        </div>
        <Button
          type="submit"
          variant="outline"
          isLoading={isVerifying}
          leftIcon={<Search className="h-4 w-4" />}
        >
          Kiểm tra mã
        </Button>
      </form>

      {/* Error */}
      {actionError ? (
        <div
          className="mt-4 flex items-start gap-2.5 rounded-xl border border-rose-200 bg-rose-50 p-3.5 text-sm text-rose-800"
          role="alert"
        >
          <AlertCircle className="mt-0.5 h-5 w-5 shrink-0 text-rose-600" />
          <span>{actionError}</span>
        </div>
      ) : null}

      {/* Verification preview */}
      {verification ? (
        <div className="mt-4 rounded-xl border border-teal-200 bg-teal-50/70 p-4">
          <div className="flex flex-wrap items-center justify-between gap-2">
            <p className="text-sm font-semibold text-teal-900">
              Mã QR hợp lệ — sẵn sàng check-in
            </p>
            <div className="flex items-center gap-2">
              <Badge tone="teal">{verification.appointmentCode}</Badge>
              <Badge tone={verification.paymentStatus === 'Paid' ? 'emerald' : 'amber'}>
                {verification.paymentStatus === 'Paid' ? 'Đã thanh toán' : 'Chưa thanh toán'}
              </Badge>
            </div>
          </div>

          <div className="mt-3 grid gap-2 text-sm text-slate-700 sm:grid-cols-2">
            <p>
              Bệnh nhân: <strong className="text-slate-900">{verification.patientFullName}</strong>
            </p>
            <p>
              Ngày khám: <strong className="text-slate-900">{verification.appointmentDate}</strong>
            </p>
            <p>
              Dịch vụ:{' '}
              <strong className="text-slate-900">{verification.serviceName || 'Khám thường'}</strong>
            </p>
          </div>

          <div className="mt-4 flex justify-end gap-2">
            <Button variant="outline" size="sm" onClick={() => setVerification(null)}>
              Hủy
            </Button>
            <Button
              size="sm"
              isLoading={isConfirming}
              leftIcon={<UserCheck className="h-4 w-4" />}
              onClick={() => void handleConfirmCheckIn()}
            >
              Xác nhận Check-in
            </Button>
          </div>
        </div>
      ) : null}

      {/* Success feedback */}
      {checkInSuccess ? (
        <div className="mt-4 flex items-start gap-2.5 rounded-xl border border-emerald-200 bg-emerald-50 p-3.5 text-sm text-emerald-900">
          <CheckCircle2 className="mt-0.5 h-5 w-5 shrink-0 text-emerald-600" />
          <div>
            <p className="font-semibold">
              Check-in thành công cho {checkInSuccess.patientFullName} (
              {checkInSuccess.appointmentCode})
            </p>
            <p className="mt-0.5 text-xs text-emerald-700">
              Trạng thái đã chuyển sang <strong>CheckedIn</strong> và mã QR đã bị vô hiệu hóa để
              tránh quét lại.
            </p>
          </div>
        </div>
      ) : null}
    </section>
  );
}
