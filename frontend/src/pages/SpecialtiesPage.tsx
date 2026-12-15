import React, { useEffect, useMemo, useState } from 'react';
import { useNavigate } from 'react-router-dom';

export interface SpecialtyItem {
  id: number;
  name: string;
  slug: string;
  description: string;
  doctorCount?: number;
  serviceCount?: number;
  highlights?: string[];
}

const FALLBACK_SPECIALTIES: SpecialtyItem[] = [
  {
    id: 1,
    name: 'Nội tổng quát',
    slug: 'noi-tong-quat',
    description: 'Khám sàng lọc, chẩn đoán và theo dõi các bệnh lý nội khoa, chuyển hóa và mạn tính.',
    doctorCount: 4,
    serviceCount: 6,
    highlights: ['Khám sức khỏe định kỳ', 'Đái tháo đường', 'Rối loạn mỡ máu'],
  },
  {
    id: 2,
    name: 'Tim mạch',
    slug: 'tim-mach',
    description: 'Tầm soát tăng huyết áp, siêu âm tim Doppler màu, điện tâm đồ và điều trị bệnh mạch vành.',
    doctorCount: 3,
    serviceCount: 5,
    highlights: ['Tăng huyết áp', 'Siêu âm tim 4D', 'Điện tâm đồ ECG'],
  },
  {
    id: 3,
    name: 'Nhi khoa',
    slug: 'nhi-khoa',
    description: 'Chăm sóc sức khỏe toàn diện cho trẻ em, điều trị hô hấp nhi và tư vấn dinh dưỡng.',
    doctorCount: 3,
    serviceCount: 5,
    highlights: ['Khám hô hấp nhi', 'Tư vấn dinh dưỡng', 'Theo dõi tăng trưởng'],
  },
  {
    id: 4,
    name: 'Da liễu',
    slug: 'da-lieu',
    description: 'Khám và điều trị các bệnh lý về da, tóc, móng và chăm sóc phục hồi da an toàn.',
    doctorCount: 2,
    serviceCount: 4,
    highlights: ['Điều trị mụn', 'Viêm da cơ địa', 'Soi da đa phổ'],
  },
  {
    id: 5,
    name: 'Tai Mũi Họng',
    slug: 'tai-mui-hong',
    description: 'Nội soi Tai Mũi Họng ống mềm không đau, điều trị viêm xoang và viêm mũi dị ứng.',
    doctorCount: 2,
    serviceCount: 4,
    highlights: ['Nội soi TMH', 'Viêm xoang mạn', 'Viêm họng cấp'],
  },
  {
    id: 6,
    name: 'Sản Phụ khoa',
    slug: 'san-phu-khoa',
    description: 'Chăm sóc thai kỳ trọn gói, siêu âm thai, tầm soát ung thư cổ tử cung định kỳ.',
    doctorCount: 2,
    serviceCount: 5,
    highlights: ['Khám thai định kỳ', 'Siêu âm sản', 'Tầm soát phụ khoa'],
  },
];

export const SpecialtiesPage: React.FC = () => {
  const [items, setItems] = useState<SpecialtyItem[]>(FALLBACK_SPECIALTIES);
  const [search, setSearch] = useState('');
  const navigate = useNavigate();

  useEffect(() => {
    let mounted = true;
    fetch('/api/specialties')
      .then((res) => (res.ok ? res.json() : null))
      .then((data) => {
        if (mounted && Array.isArray(data) && data.length > 0) {
          setItems(data);
        }
      })
      .catch(() => {});
    return () => {
      mounted = false;
    };
  }, []);

  const filtered = useMemo(
    () =>
      items.filter((s) =>
        `${s.name} ${s.description}`.toLowerCase().includes(search.trim().toLowerCase()),
      ),
    [items, search],
  );

  return (
    <section className="mx-auto max-w-6xl space-y-6 p-4 md:p-6">
      <header className="rounded-2xl bg-gradient-to-r from-slate-900 via-teal-900 to-teal-700 p-6 text-white shadow-lg md:p-8">
        <span className="inline-block rounded-full bg-teal-400/20 px-3 py-1 text-xs font-semibold text-teal-200 ring-1 ring-teal-300/30">
          Vai trò 2 · Danh mục phòng khám
        </span>
        <h1 className="mt-2.5 text-2xl font-bold md:text-3xl">Danh mục Chuyên khoa</h1>
        <p className="mt-1.5 text-sm text-slate-200">
          Khám phá các chuyên khoa mũi nhọn tại ClinicHub, xem bác sĩ phụ trách và bảng giá dịch vụ tương ứng.
        </p>
      </header>

      <div className="rounded-2xl border border-slate-200 bg-white p-4 shadow-sm">
        <input
          type="search"
          placeholder="Tìm kiếm chuyên khoa (VD: Tim mạch, Nhi khoa, Da liễu...)"
          value={search}
          onChange={(e) => setSearch(e.target.value)}
          className="w-full rounded-xl border border-slate-300 px-4 py-2.5 text-sm outline-none transition focus:border-teal-600 focus:ring-2 focus:ring-teal-500/20"
        />
      </div>

      <div className="grid gap-5 sm:grid-cols-2 lg:grid-cols-3">
        {filtered.map((spec) => (
          <article key={spec.id} className="ch-card flex flex-col justify-between p-5">
            <div>
              <div className="flex items-center justify-between">
                <div className="flex h-11 w-11 items-center justify-center rounded-xl bg-teal-50 text-lg font-bold text-teal-700">
                  {spec.name.charAt(0)}
                </div>
                <span className="rounded-full bg-slate-100 px-2.5 py-1 text-xs font-medium text-slate-600">
                  {spec.doctorCount ?? 2} bác sĩ · {spec.serviceCount ?? 4} dịch vụ
                </span>
              </div>
              <h3 className="mt-3 text-lg font-bold text-slate-900">{spec.name}</h3>
              <p className="mt-1.5 text-sm leading-relaxed text-slate-600">{spec.description}</p>
              {spec.highlights && spec.highlights.length > 0 && (
                <div className="mt-3 flex flex-wrap gap-1.5">
                  {spec.highlights.map((tag) => (
                    <span
                      key={tag}
                      className="rounded-md bg-teal-50/70 px-2 py-0.5 text-[11px] font-medium text-teal-800"
                    >
                      {tag}
                    </span>
                  ))}
                </div>
              )}
            </div>

            <div className="mt-5 flex gap-2 border-t border-slate-100 pt-4">
              <button
                type="button"
                className="ch-btn ch-btn-outline flex-1"
                onClick={() => navigate(`/services?specialtyId=${spec.id}`)}
              >
                Xem dịch vụ
              </button>
              <button
                type="button"
                className="ch-btn ch-btn-primary flex-1"
                onClick={() => navigate(`/doctors?specialtyId=${spec.id}`)}
              >
                Xem bác sĩ
              </button>
            </div>
          </article>
        ))}
      </div>
    </section>
  );
};
export default SpecialtiesPage;
