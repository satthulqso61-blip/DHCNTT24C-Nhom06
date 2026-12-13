import React, { useEffect, useState } from 'react';

export interface ClinicInfoData {
  clinicName: string;
  slogan: string;
  aboutContent: string;
  address: string;
  hotline: string;
  email: string;
  workingHours: string;
}

const DEFAULT_INFO: ClinicInfoData = {
  clinicName: 'Phòng khám Đa khoa ClinicHub',
  slogan: 'Tận tâm chăm sóc – Kết nối y tế thông minh',
  aboutContent:
    'ClinicHub là hệ thống phòng khám đa khoa hiện đại, quy tụ đội ngũ bác sĩ chuyên khoa giàu kinh nghiệm, trang thiết bị chẩn đoán tiên tiến và quy trình đặt lịch – check-in bằng mã QR giúp giảm tối đa thời gian chờ đợi.',
  address: '123 Đường Nguyễn Văn Cừ, Quận 5, TP. Hồ Chí Minh',
  hotline: '1900 6868',
  email: 'lienhe@clinichub.vn',
  workingHours: 'Thứ 2 – Thứ 7: 07:30 – 20:00 | Chủ nhật: 08:00 – 12:00',
};

export const AboutPage: React.FC = () => {
  const [info, setInfo] = useState<ClinicInfoData>(DEFAULT_INFO);
  const [sentToast, setSentToast] = useState(false);

  useEffect(() => {
    let mounted = true;
    fetch('/api/clinic-info')
      .then((res) => (res.ok ? res.json() : null))
      .then((data) => {
        if (mounted && data && data.clinicName) {
          setInfo(data);
        }
      })
      .catch(() => {});
    return () => {
      mounted = false;
    };
  }, []);

  const handleSubmit = (e: React.FormEvent<HTMLFormElement>) => {
    e.preventDefault();
    e.currentTarget.reset();
    setSentToast(true);
    setTimeout(() => setSentToast(false), 3000);
  };

  const pillars = [
    { title: 'Bác sĩ đầu ngành', desc: '100% bác sĩ có chứng chỉ hành nghề và kinh nghiệm lâm sàng trên 8 năm.' },
    { title: 'Thiết bị chuẩn quốc tế', desc: 'Hệ thống siêu âm 4D, nội soi HD và xét nghiệm sinh hóa tự động.' },
    { title: 'Đặt lịch & QR Check-in', desc: 'Chọn đúng bác sĩ, đúng khung giờ trống, không phải xếp hàng chờ lâu.' },
    { title: 'Chi phí minh bạch', desc: 'Bảng giá dịch vụ niêm yết công khai trước khi thực hiện.' },
  ];

  return (
    <section className="mx-auto max-w-6xl space-y-6 p-4 md:p-6">
      <header className="rounded-2xl bg-gradient-to-r from-slate-900 via-teal-900 to-teal-700 p-6 text-white shadow-lg md:p-8">
        <span className="inline-block rounded-full bg-teal-400/20 px-3 py-1 text-xs font-semibold text-teal-200 ring-1 ring-teal-300/30">
          Vai trò 2 · Giới thiệu &amp; Liên hệ
        </span>
        <h1 className="mt-2.5 text-2xl font-bold md:text-3xl">{info.clinicName}</h1>
        <p className="mt-1.5 text-sm text-teal-100">{info.slogan}</p>
      </header>

      <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
        {pillars.map((item) => (
          <div key={item.title} className="ch-card p-4">
            <h3 className="text-sm font-bold text-teal-700">{item.title}</h3>
            <p className="mt-1.5 text-xs leading-relaxed text-slate-600">{item.desc}</p>
          </div>
        ))}
      </div>

      <div className="grid gap-6 lg:grid-cols-2">
        <div className="ch-card space-y-4 p-6">
          <h2 className="text-lg font-bold text-slate-900">Thông tin liên hệ chính thức</h2>
          <p className="text-sm leading-relaxed text-slate-600">{info.aboutContent}</p>
          <dl className="space-y-3 border-t border-slate-100 pt-4 text-sm">
            <div>
              <dt className="font-semibold text-slate-900">Địa chỉ phòng khám:</dt>
              <dd className="text-slate-600">{info.address}</dd>
            </div>
            <div>
              <dt className="font-semibold text-slate-900">Tổng đài đặt lịch &amp; CSKH:</dt>
              <dd className="text-base font-bold text-teal-700">{info.hotline}</dd>
            </div>
            <div>
              <dt className="font-semibold text-slate-900">Email hỗ trợ:</dt>
              <dd className="text-slate-600">{info.email}</dd>
            </div>
            <div>
              <dt className="font-semibold text-slate-900">Giờ làm việc:</dt>
              <dd className="text-slate-600">{info.workingHours}</dd>
            </div>
          </dl>
        </div>

        <form onSubmit={handleSubmit} className="ch-card space-y-4 p-6">
          <h2 className="text-lg font-bold text-slate-900">Gửi liên hệ &amp; Góp ý</h2>
          <p className="text-xs text-slate-500">
            Bộ phận Chăm sóc khách hàng sẽ phản hồi trong vòng 15 phút giờ hành chính.
          </p>
          <input
            required
            type="text"
            placeholder="Họ và tên của bạn"
            className="w-full rounded-xl border border-slate-300 px-4 py-2.5 text-sm outline-none focus:border-teal-600"
          />
          <input
            required
            type="tel"
            placeholder="Số điện thoại liên hệ"
            className="w-full rounded-xl border border-slate-300 px-4 py-2.5 text-sm outline-none focus:border-teal-600"
          />
          <textarea
            required
            rows={4}
            placeholder="Nội dung cần tư vấn..."
            className="w-full rounded-xl border border-slate-300 px-4 py-2.5 text-sm outline-none focus:border-teal-600"
          />
          <button type="submit" className="ch-btn ch-btn-primary w-full">
            Gửi yêu cầu hỗ trợ
          </button>
        </form>
      </div>

      {sentToast && (
        <div className="fixed right-6 bottom-6 z-50 rounded-xl bg-emerald-600 px-5 py-3 text-sm font-semibold text-white shadow-lg">
          Đã gửi thông tin liên hệ thành công!
        </div>
      )}
    </section>
  );
};
export default AboutPage;
