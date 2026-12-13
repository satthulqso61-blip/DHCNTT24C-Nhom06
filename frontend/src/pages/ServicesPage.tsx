import React, { useEffect, useMemo, useState } from 'react';
import { useNavigate, useSearchParams } from 'react-router-dom';

export interface MedicalServiceItem {
  id: number;
  specialtyId: number;
  specialtyName?: string;
  name: string;
  description: string;
  price: number;
  durationMinutes: number;
  preparationNote?: string;
}

const FALLBACK_SERVICES: MedicalServiceItem[] = [
  {
    id: 1,
    specialtyId: 1,
    specialtyName: 'Nội tổng quát',
    name: 'Khám sức khỏe tổng quát tiêu chuẩn',
    description: 'Đánh giá chỉ số sinh hiệu, khám lâm sàng nội khoa, đo đường huyết và tư vấn kết quả.',
    price: 350000,
    durationMinutes: 30,
    preparationNote: 'Nhịn ăn sáng 6-8 tiếng trước khi lấy máu xét nghiệm.',
  },
  {
    id: 2,
    specialtyId: 1,
    specialtyName: 'Nội tổng quát',
    name: 'Gói tầm soát Đái tháo đường & Mỡ máu',
    description: 'Xét nghiệm HbA1c, Glucose đói, bộ 4 chỉ số Lipid máu và tư vấn chế độ dinh dưỡng.',
    price: 620000,
    durationMinutes: 40,
    preparationNote: 'Chỉ uống nước lọc trước giờ khám, không uống cà phê hoặc sữa.',
  },
  {
    id: 3,
    specialtyId: 2,
    specialtyName: 'Tim mạch',
    name: 'Siêu âm tim Doppler màu 4D',
    description: 'Đánh giá cấu trúc, chức năng van tim và huyết động học bằng đầu dò độ phân giải cao.',
    price: 550000,
    durationMinutes: 25,
    preparationNote: 'Không cần nhịn ăn, mang theo hồ sơ tim mạch cũ nếu có.',
  },
  {
    id: 4,
    specialtyId: 2,
    specialtyName: 'Tim mạch',
    name: 'Khám Tim mạch & Đo điện tâm đồ (ECG)',
    description: 'Ghi nhận hoạt động điện học của tim 12 chuyển đạo, phát hiện sớm rối loạn nhịp tim.',
    price: 320000,
    durationMinutes: 20,
    preparationNote: 'Nghỉ ngơi tại chỗ 10 phút trước khi đo điện tim.',
  },
  {
    id: 5,
    specialtyId: 3,
    specialtyName: 'Nhi khoa',
    name: 'Khám Nhi & Tư vấn dinh dưỡng phát triển',
    description: 'Theo dõi tăng trưởng chiều cao, cân nặng, khám hô hấp và xây dựng thực đơn theo độ tuổi.',
    price: 280000,
    durationMinutes: 30,
    preparationNote: 'Mang theo sổ tiêm chủng của bé.',
  },
  {
    id: 6,
    specialtyId: 4,
    specialtyName: 'Da liễu',
    name: 'Soi da đa phổ & Phác đồ điều trị chuyên sâu',
    description: 'Phân tích độ ẩm, sắc tố, tình trạng nang lông bằng máy soi da và lên phác đồ cá nhân hóa.',
    price: 320000,
    durationMinutes: 25,
    preparationNote: 'Không trang điểm hoặc thoa kem chống nắng đậm trước khi soi da.',
  },
  {
    id: 7,
    specialtyId: 5,
    specialtyName: 'Tai Mũi Họng',
    name: 'Nội soi Tai Mũi Họng ống mềm',
    description: 'Quan sát rõ hốc mũi, vòm họng, thanh quản với màn hình HD giúp chẩn đoán chính xác.',
    price: 300000,
    durationMinutes: 15,
    preparationNote: 'Thao tác nhẹ nhàng, phù hợp cả người lớn và trẻ em.',
  },
  {
    id: 8,
    specialtyId: 6,
    specialtyName: 'Sản Phụ khoa',
    name: 'Khám thai định kỳ & Siêu âm sản khoa',
    description: 'Theo dõi chỉ số phát triển thai nhi, tim thai và tư vấn dinh dưỡng từng tam cá nguyệt.',
    price: 450000,
    durationMinutes: 30,
    preparationNote: 'Mang theo kết quả siêu âm các lần khám trước.',
  },
];

export const ServicesPage: React.FC = () => {
  const [searchParams] = useSearchParams();
  const initialSpec = searchParams.get('specialtyId');
  const [services, setServices] = useState<MedicalServiceItem[]>(FALLBACK_SERVICES);
  const [search, setSearch] = useState('');
  const [specialtyFilter, setSpecialtyFilter] = useState<number | 'ALL'>(
    initialSpec ? Number(initialSpec) : 'ALL',
  );
  const [activeService, setActiveService] = useState<MedicalServiceItem | null>(null);
  const navigate = useNavigate();

  useEffect(() => {
    let mounted = true;
    fetch('/api/services')
      .then((res) => (res.ok ? res.json() : null))
      .then((data) => {
        if (mounted && Array.isArray(data) && data.length > 0) {
          setServices(data);
        }
      })
      .catch(() => {});
    return () => {
      mounted = false;
    };
  }, []);

  const filtered = useMemo(() => {
    return services.filter((item) => {
      const matchSearch = `${item.name} ${item.description}`
        .toLowerCase()
        .includes(search.trim().toLowerCase());
      const matchSpec = specialtyFilter === 'ALL' || item.specialtyId === specialtyFilter;
      return matchSearch && matchSpec;
    });
  }, [services, search, specialtyFilter]);

  const formatVnd = (value: number) =>
    new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND' }).format(value);

  return (
    <section className="mx-auto max-w-6xl space-y-6 p-4 md:p-6">
      <header className="rounded-2xl bg-gradient-to-r from-slate-900 via-teal-900 to-teal-700 p-6 text-white shadow-lg md:p-8">
        <span className="inline-block rounded-full bg-teal-400/20 px-3 py-1 text-xs font-semibold text-teal-200 ring-1 ring-teal-300/30">
          Vai trò 2 · Bảng giá &amp; Dịch vụ
        </span>
        <h1 className="mt-2.5 text-2xl font-bold md:text-3xl">Danh mục Dịch vụ khám</h1>
        <p className="mt-1.5 text-sm text-slate-200">
          Niêm yết công khai chi phí, thời lượng thực hiện và hướng dẫn chuẩn bị trước khi khám.
        </p>
      </header>

      <div className="flex flex-col gap-3 rounded-2xl border border-slate-200 bg-white p-4 shadow-sm sm:flex-row">
        <input
          type="search"
          placeholder="Tìm tên dịch vụ hoặc gói khám..."
          value={search}
          onChange={(e) => setSearch(e.target.value)}
          className="flex-1 rounded-xl border border-slate-300 px-4 py-2.5 text-sm outline-none transition focus:border-teal-600 focus:ring-2 focus:ring-teal-500/20"
        />
        <select
          value={specialtyFilter}
          onChange={(e) =>
            setSpecialtyFilter(e.target.value === 'ALL' ? 'ALL' : Number(e.target.value))
          }
          className="rounded-xl border border-slate-300 bg-white px-4 py-2.5 text-sm outline-none transition focus:border-teal-600 focus:ring-2 focus:ring-teal-500/20 sm:w-64"
        >
          <option value="ALL">Tất cả chuyên khoa</option>
          <option value={1}>Nội tổng quát</option>
          <option value={2}>Tim mạch</option>
          <option value={3}>Nhi khoa</option>
          <option value={4}>Da liễu</option>
          <option value={5}>Tai Mũi Họng</option>
          <option value={6}>Sản Phụ khoa</option>
        </select>
      </div>

      <div className="grid gap-5 md:grid-cols-2">
        {filtered.map((srv) => (
          <article key={srv.id} className="ch-card flex flex-col justify-between p-5">
            <div>
              <div className="flex items-center justify-between gap-2">
                <span className="rounded-full bg-teal-50 px-2.5 py-0.5 text-xs font-semibold text-teal-700">
                  {srv.specialtyName || `Chuyên khoa #${srv.specialtyId}`}
                </span>
                <span className="text-xs font-medium text-slate-500">
                  Thời gian: {srv.durationMinutes} phút
                </span>
              </div>
              <h3 className="mt-3 text-lg font-bold text-slate-900">{srv.name}</h3>
              <p className="mt-1.5 text-sm leading-relaxed text-slate-600">{srv.description}</p>
            </div>

            <div className="mt-5 flex items-center justify-between border-t border-slate-100 pt-4">
              <div>
                <span className="block text-xs text-slate-400">Chi phí niêm yết</span>
                <span className="text-lg font-bold text-teal-700">{formatVnd(srv.price)}</span>
              </div>
              <div className="flex gap-2">
                <button
                  type="button"
                  className="ch-btn ch-btn-outline"
                  onClick={() => setActiveService(srv)}
                >
                  Chi tiết
                </button>
                <button
                  type="button"
                  className="ch-btn ch-btn-primary"
                  onClick={() => navigate('/appointments/book')}
                >
                  Đặt lịch
                </button>
              </div>
            </div>
          </article>
        ))}
      </div>

      {activeService && (
        <div
          className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/50 p-4 backdrop-blur-xs"
          onClick={() => setActiveService(null)}
        >
          <div
            className="w-full max-w-lg rounded-2xl bg-white p-6 shadow-2xl"
            onClick={(e) => e.stopPropagation()}
          >
            <span className="rounded-full bg-teal-50 px-3 py-1 text-xs font-semibold text-teal-700">
              {activeService.specialtyName}
            </span>
            <h2 className="mt-2 text-xl font-bold text-slate-900">{activeService.name}</h2>
            <p className="mt-2 text-sm leading-relaxed text-slate-600">{activeService.description}</p>
            <div className="mt-4 grid grid-cols-2 gap-3 rounded-xl bg-slate-50 p-4 text-sm">
              <div>
                <span className="block text-xs text-slate-500">Chi phí</span>
                <strong className="text-base text-teal-700">{formatVnd(activeService.price)}</strong>
              </div>
              <div>
                <span className="block text-xs text-slate-500">Thời gian dự kiến</span>
                <strong className="text-base text-slate-900">{activeService.durationMinutes} phút</strong>
              </div>
            </div>
            {activeService.preparationNote && (
              <div className="mt-3 rounded-xl bg-amber-50 p-3 text-xs text-amber-900">
                <strong>Lưu ý chuẩn bị:</strong> {activeService.preparationNote}
              </div>
            )}
            <div className="mt-6 flex justify-end gap-3">
              <button
                type="button"
                className="ch-btn ch-btn-outline"
                onClick={() => setActiveService(null)}
              >
                Đóng
              </button>
              <button
                type="button"
                className="ch-btn ch-btn-primary"
                onClick={() => navigate('/appointments/book')}
              >
                Đặt lịch dịch vụ này
              </button>
            </div>
          </div>
        </div>
      )}
    </section>
  );
};
export default ServicesPage;
