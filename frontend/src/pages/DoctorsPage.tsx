import React, { useEffect, useMemo, useState } from 'react';
import { useNavigate, useSearchParams } from 'react-router-dom';

export interface DoctorItem {
  id: number;
  fullName: string;
  degree: string;
  specialtyId: number;
  specialtyName: string;
  experienceYears: number;
  rating: number;
  reviewCount: number;
  scheduleSummary: string;
  bio: string;
  avatarUrl: string;
  services: string[];
}

export interface SpecialtyOption {
  id: number;
  name: string;
}

const FALLBACK_SPECIALTIES: SpecialtyOption[] = [
  { id: 1, name: 'Nội tổng quát' },
  { id: 2, name: 'Tim mạch' },
  { id: 3, name: 'Nhi khoa' },
  { id: 4, name: 'Da liễu' },
  { id: 5, name: 'Tai Mũi Họng' },
  { id: 6, name: 'Sản Phụ khoa' },
];

const FALLBACK_DOCTORS: DoctorItem[] = [
  {
    id: 1,
    fullName: 'Nguyễn Minh Tuấn',
    degree: 'BS.CKII',
    specialtyId: 2,
    specialtyName: 'Tim mạch',
    experienceYears: 14,
    rating: 4.9,
    reviewCount: 128,
    scheduleSummary: 'Thứ 2, Thứ 4, Thứ 6 (08:00 - 17:00)',
    bio: 'Nguyên Phó khoa Tim mạch can thiệp, chuyên điều trị tăng huyết áp, rối loạn nhịp tim và tầm soát bệnh lý mạch vành.',
    avatarUrl: 'https://images.unsplash.com/photo-1612349317150-e413f6a5b16d?auto=format&fit=crop&w=400&q=80',
    services: ['Khám Tim mạch chuyên sâu', 'Siêu âm tim Doppler', 'Điện tâm đồ (ECG)'],
  },
  {
    id: 2,
    fullName: 'Trần Thảo Vy',
    degree: 'ThS.BS',
    specialtyId: 3,
    specialtyName: 'Nhi khoa',
    experienceYears: 9,
    rating: 4.9,
    reviewCount: 96,
    scheduleSummary: 'Thứ 2 - Thứ 7 (07:30 - 16:30)',
    bio: 'Tốt nghiệp Thạc sĩ Nhi khoa ĐH Y Dược TP.HCM, chuyên khám hô hấp trẻ em, tư vấn dinh dưỡng và lịch tiêm chủng.',
    avatarUrl: 'https://images.unsplash.com/photo-1559839734-2b71ea197ec2?auto=format&fit=crop&w=400&q=80',
    services: ['Khám Nhi tổng quát', 'Tư vấn dinh dưỡng nhi', 'Khám hô hấp trẻ em'],
  },
  {
    id: 3,
    fullName: 'Lê Hoàng Nam',
    degree: 'TS.BS',
    specialtyId: 1,
    specialtyName: 'Nội tổng quát',
    experienceYears: 16,
    rating: 4.8,
    reviewCount: 142,
    scheduleSummary: 'Thứ 3, Thứ 5, Thứ 7 (08:00 - 17:30)',
    bio: 'Hơn 16 năm kinh nghiệm khám tổng quát, quản lý bệnh mạn tính (đái tháo đường, mỡ máu, gan nhiễm mỡ) và tầm soát sức khỏe.',
    avatarUrl: 'https://images.unsplash.com/photo-1537368910025-700350fe46c7?auto=format&fit=crop&w=400&q=80',
    services: ['Khám sức khỏe tổng quát', 'Tầm soát đái tháo đường', 'Tư vấn nội khoa'],
  },
  {
    id: 4,
    fullName: 'Phạm Ngọc Lan',
    degree: 'BS.CKI',
    specialtyId: 4,
    specialtyName: 'Da liễu',
    experienceYears: 8,
    rating: 4.9,
    reviewCount: 84,
    scheduleSummary: 'Thứ 2 - Thứ 6 (09:00 - 19:00)',
    bio: 'Chuyên điều trị mụn trứng cá, viêm da cơ địa, dị ứng da và tư vấn chăm sóc phục hồi hàng rào bảo vệ da.',
    avatarUrl: 'https://images.unsplash.com/photo-1594824476967-48c8b964273f?auto=format&fit=crop&w=400&q=80',
    services: ['Khám Da liễu tổng quát', 'Soi da chuyên sâu', 'Điều trị viêm da cơ địa'],
  },
  {
    id: 5,
    fullName: 'Võ Đức Huy',
    degree: 'BS.CKI',
    specialtyId: 5,
    specialtyName: 'Tai Mũi Họng',
    experienceYears: 11,
    rating: 4.8,
    reviewCount: 73,
    scheduleSummary: 'Thứ 2, Thứ 3, Thứ 5, Thứ 7 (08:00 - 17:00)',
    bio: 'Chuyên nội soi chẩn đoán viêm xoang, viêm mũi dị ứng, viêm họng hạt và các bệnh lý thanh quản ở người lớn & trẻ em.',
    avatarUrl: 'https://images.unsplash.com/photo-1622253692010-333f2da6031d?auto=format&fit=crop&w=400&q=80',
    services: ['Nội soi Tai Mũi Họng', 'Điều trị viêm xoang', 'Rửa mũi xoang chuyên sâu'],
  },
  {
    id: 6,
    fullName: 'Đặng Thu Hà',
    degree: 'ThS.BS',
    specialtyId: 6,
    specialtyName: 'Sản Phụ khoa',
    experienceYears: 12,
    rating: 5.0,
    reviewCount: 115,
    scheduleSummary: 'Thứ 3, Thứ 4, Thứ 6, Chủ nhật (08:00 - 16:00)',
    bio: 'Chuyên theo dõi thai kỳ an toàn, siêu âm 4D, tầm soát ung thư cổ tử cung và tư vấn sức khỏe sinh sản.',
    avatarUrl: 'https://images.unsplash.com/photo-1651008376811-b90baee60c1f?auto=format&fit=crop&w=400&q=80',
    services: ['Khám thai định kỳ', 'Siêu âm sản phụ khoa', 'Tầm soát cổ tử cung'],
  },
];

export const DoctorsPage: React.FC = () => {
  const [searchParams] = useSearchParams();
  const initialSpec = searchParams.get('specialtyId');
  const [doctors, setDoctors] = useState<DoctorItem[]>(FALLBACK_DOCTORS);
  const [specialties, setSpecialties] = useState<SpecialtyOption[]>(FALLBACK_SPECIALTIES);
  const [search, setSearch] = useState('');
  const [selectedSpecialty, setSelectedSpecialty] = useState<number | 'ALL'>(
    initialSpec ? Number(initialSpec) : 'ALL',
  );
  const [activeDoctor, setActiveDoctor] = useState<DoctorItem | null>(null);
  const navigate = useNavigate();

  useEffect(() => {
    let mounted = true;
    fetch('/api/specialties')
      .then((res) => (res.ok ? res.json() : null))
      .then((data) => {
        if (mounted && Array.isArray(data) && data.length > 0) {
          setSpecialties(data.map((s: any) => ({ id: Number(s.id), name: s.name })));
        }
      })
      .catch(() => {});

    fetch('/api/doctors')
      .then((res) => (res.ok ? res.json() : null))
      .then((data) => {
        if (mounted && Array.isArray(data) && data.length > 0) {
          setDoctors(data);
        }
      })
      .catch(() => {});

    return () => {
      mounted = false;
    };
  }, []);

  const filteredDoctors = useMemo(() => {
    return doctors.filter((d) => {
      const matchName = `${d.degree} ${d.fullName}`
        .toLowerCase()
        .includes(search.trim().toLowerCase());
      const matchSpec = selectedSpecialty === 'ALL' || d.specialtyId === selectedSpecialty;
      return matchName && matchSpec;
    });
  }, [doctors, search, selectedSpecialty]);

  return (
    <section className="mx-auto max-w-6xl space-y-6 p-4 md:p-6">
      <header className="relative overflow-hidden rounded-2xl bg-gradient-to-r from-slate-900 via-teal-900 to-teal-700 p-6 text-white shadow-lg md:p-8">
        <div className="relative z-10 flex flex-col justify-between gap-6 md:flex-row md:items-end">
          <div>
            <span className="inline-block rounded-full bg-teal-400/20 px-3 py-1 text-xs font-semibold text-teal-200 ring-1 ring-teal-300/30">
              Vai trò 2 · Đội ngũ chuyên gia
            </span>
            <h1 className="mt-2.5 text-2xl font-bold md:text-3xl">Đội ngũ Chuyên gia &amp; Bác sĩ</h1>
            <p className="mt-1.5 max-w-2xl text-sm text-slate-200">
              Tra cứu thông tin bác sĩ theo tên hoặc lọc theo chuyên khoa, xem lịch làm việc và đặt lịch khám trực tuyến nhanh chóng.
            </p>
          </div>
          <div className="grid grid-cols-3 gap-3 text-center">
            <div className="rounded-xl bg-white/10 px-4 py-2.5 backdrop-blur-xs">
              <div className="text-xl font-bold">{doctors.length}+</div>
              <div className="text-[11px] text-teal-100">Bác sĩ</div>
            </div>
            <div className="rounded-xl bg-white/10 px-4 py-2.5 backdrop-blur-xs">
              <div className="text-xl font-bold">{specialties.length}</div>
              <div className="text-[11px] text-teal-100">Chuyên khoa</div>
            </div>
            <div className="rounded-xl bg-white/10 px-4 py-2.5 backdrop-blur-xs">
              <div className="text-xl font-bold">4.9★</div>
              <div className="text-[11px] text-teal-100">Đánh giá</div>
            </div>
          </div>
        </div>
      </header>

      <div className="flex flex-col gap-3 rounded-2xl border border-slate-200 bg-white p-4 shadow-sm sm:flex-row">
        <input
          type="search"
          placeholder="Tìm theo tên hoặc học hàm bác sĩ..."
          value={search}
          onChange={(e) => setSearch(e.target.value)}
          className="flex-1 rounded-xl border border-slate-300 px-4 py-2.5 text-sm outline-none transition focus:border-teal-600 focus:ring-2 focus:ring-teal-500/20"
        />
        <select
          value={selectedSpecialty}
          onChange={(e) =>
            setSelectedSpecialty(e.target.value === 'ALL' ? 'ALL' : Number(e.target.value))
          }
          className="rounded-xl border border-slate-300 bg-white px-4 py-2.5 text-sm outline-none transition focus:border-teal-600 focus:ring-2 focus:ring-teal-500/20 sm:w-64"
        >
          <option value="ALL">Tất cả chuyên khoa ({specialties.length})</option>
          {specialties.map((s) => (
            <option key={s.id} value={s.id}>
              {s.name}
            </option>
          ))}
        </select>
      </div>

      {filteredDoctors.length === 0 ? (
        <div className="rounded-2xl border border-dashed border-slate-300 bg-white p-10 text-center text-sm text-slate-500">
          Không tìm thấy bác sĩ phù hợp với bộ lọc hiện tại.
        </div>
      ) : (
        <div className="grid gap-5 sm:grid-cols-2 lg:grid-cols-3">
          {filteredDoctors.map((doc) => (
            <article key={doc.id} className="ch-card flex flex-col justify-between p-5">
              <div>
                <div className="flex items-start gap-4">
                  <img
                    src={doc.avatarUrl}
                    alt={doc.fullName}
                    className="h-16 w-16 shrink-0 rounded-full border-2 border-teal-200 object-cover"
                  />
                  <div className="min-w-0 flex-1">
                    <div className="flex items-center justify-between gap-2">
                      <span className="inline-block rounded-full bg-teal-50 px-2.5 py-0.5 text-xs font-semibold text-teal-700">
                        {doc.specialtyName}
                      </span>
                      <span className="text-xs font-semibold text-amber-600">
                        ★ {doc.rating} ({doc.reviewCount})
                      </span>
                    </div>
                    <h3 className="mt-1.5 truncate text-base font-bold text-slate-900">
                      {doc.degree} {doc.fullName}
                    </h3>
                    <p className="text-xs text-slate-500">{doc.experienceYears} năm kinh nghiệm</p>
                  </div>
                </div>
                <p className="mt-3 line-clamp-2 text-sm text-slate-600">{doc.bio}</p>
                <p className="mt-2.5 rounded-lg bg-slate-50 px-3 py-1.5 text-xs text-slate-600">
                  <strong className="text-slate-800">Lịch khám:</strong> {doc.scheduleSummary}
                </p>
              </div>

              <div className="mt-5 flex gap-2">
                <button
                  type="button"
                  className="ch-btn ch-btn-outline flex-1"
                  onClick={() => setActiveDoctor(doc)}
                >
                  Xem chi tiết
                </button>
                <button
                  type="button"
                  className="ch-btn ch-btn-primary flex-1"
                  onClick={() => navigate(`/appointments/book?doctorId=${doc.id}`)}
                >
                  Đặt lịch khám
                </button>
              </div>
            </article>
          ))}
        </div>
      )}

      {activeDoctor && (
        <div
          className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/50 p-4 backdrop-blur-xs"
          onClick={() => setActiveDoctor(null)}
        >
          <div
            className="w-full max-w-lg rounded-2xl bg-white p-6 shadow-2xl"
            onClick={(e) => e.stopPropagation()}
          >
            <div className="flex items-center gap-4">
              <img
                src={activeDoctor.avatarUrl}
                alt={activeDoctor.fullName}
                className="h-20 w-20 rounded-full border-2 border-teal-500 object-cover"
              />
              <div>
                <span className="inline-block rounded-full bg-teal-50 px-3 py-1 text-xs font-semibold text-teal-700">
                  {activeDoctor.specialtyName}
                </span>
                <h2 className="mt-1 text-xl font-bold text-slate-900">
                  {activeDoctor.degree} {activeDoctor.fullName}
                </h2>
                <p className="text-sm text-slate-500">
                  {activeDoctor.experienceYears} năm kinh nghiệm · ★ {activeDoctor.rating} ({activeDoctor.reviewCount} đánh giá)
                </p>
              </div>
            </div>

            <div className="mt-4 space-y-3 text-sm text-slate-700">
              <p className="leading-relaxed">{activeDoctor.bio}</p>
              <div className="rounded-xl bg-teal-50/60 p-3 text-xs text-teal-900">
                <strong>Lịch làm việc dự kiến:</strong> {activeDoctor.scheduleSummary}
              </div>
              {activeDoctor.services?.length > 0 && (
                <div>
                  <h4 className="font-semibold text-slate-900">Dịch vụ phụ trách:</h4>
                  <ul className="mt-1.5 flex flex-wrap gap-2">
                    {activeDoctor.services.map((srv) => (
                      <li
                        key={srv}
                        className="rounded-lg bg-slate-100 px-2.5 py-1 text-xs font-medium text-slate-700"
                      >
                        {srv}
                      </li>
                    ))}
                  </ul>
                </div>
              )}
            </div>

            <div className="mt-6 flex justify-end gap-3">
              <button
                type="button"
                className="ch-btn ch-btn-outline"
                onClick={() => setActiveDoctor(null)}
              >
                Đóng
              </button>
              <button
                type="button"
                className="ch-btn ch-btn-primary"
                onClick={() => navigate(`/appointments/book?doctorId=${activeDoctor.id}`)}
              >
                Đặt lịch với bác sĩ này
              </button>
            </div>
          </div>
        </div>
      )}
    </section>
  );
};
export default DoctorsPage;
