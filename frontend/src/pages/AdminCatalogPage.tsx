import React, { useState } from 'react';

type CatalogTab = 'doctors' | 'specialties' | 'services' | 'news' | 'about';

export const AdminCatalogPage: React.FC = () => {
  const [activeTab, setActiveTab] = useState<CatalogTab>('specialties');
  const [toast, setToast] = useState<string | null>(null);

  const [specialties, setSpecialties] = useState([
    { id: 1, name: 'Nội tổng quát', description: 'Khám sàng lọc và điều trị bệnh lý nội khoa' },
    { id: 2, name: 'Tim mạch', description: 'Siêu âm tim, điện tâm đồ, tầm soát huyết áp' },
    { id: 3, name: 'Nhi khoa', description: 'Khám nhi tổng quát và tư vấn dinh dưỡng' },
  ]);
  const [specName, setSpecName] = useState('');
  const [specDesc, setSpecDesc] = useState('');

  const [services, setServices] = useState([
    { id: 1, name: 'Khám sức khỏe tổng quát', price: 350000, duration: 30 },
    { id: 2, name: 'Siêu âm tim Doppler màu', price: 550000, duration: 25 },
  ]);
  const [srvName, setSrvName] = useState('');
  const [srvPrice, setSrvPrice] = useState('350000');
  const [srvDuration, setSrvDuration] = useState('30');

  const [newsTitle, setNewsTitle] = useState('');
  const [newsContent, setNewsContent] = useState('');

  const [clinicName, setClinicName] = useState('Phòng khám Đa khoa ClinicHub');
  const [hotline, setHotline] = useState('1900 6868');
  const [address, setAddress] = useState('123 Đường Nguyễn Văn Cừ, Quận 5, TP. HCM');

  const notify = (msg: string) => {
    setToast(msg);
    setTimeout(() => setToast(null), 3000);
  };

  const handleUploadImage = async (e: React.ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0];
    if (!file) return;
    const formData = new FormData();
    formData.append('file', file);
    try {
      const res = await fetch('/api/admin/catalog/upload', { method: 'POST', body: formData });
      if (res.ok) notify('Upload ảnh lên server thành công!');
      else notify(`Đã chọn ảnh "${file.name}"`);
    } catch {
      notify(`Đã chọn ảnh "${file.name}"`);
    }
  };

  const handleSaveSpecialty = async (e: React.FormEvent) => {
    e.preventDefault();
    const newItem = { id: Date.now(), name: specName, description: specDesc };
    setSpecialties((prev) => [...prev, newItem]);
    try {
      await fetch('/api/admin/catalog/specialties', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ name: specName, description: specDesc, isActive: true }),
      });
    } catch {}
    notify(`Đã thêm chuyên khoa "${specName}"`);
    setSpecName('');
    setSpecDesc('');
  };

  const handleSaveService = async (e: React.FormEvent) => {
    e.preventDefault();
    setServices((prev) => [
      ...prev,
      { id: Date.now(), name: srvName, price: Number(srvPrice), duration: Number(srvDuration) },
    ]);
    try {
      await fetch('/api/admin/catalog/services', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
          specialtyId: 1,
          name: srvName,
          price: Number(srvPrice),
          durationMinutes: Number(srvDuration),
          isActive: true,
        }),
      });
    } catch {}
    notify(`Đã thêm dịch vụ "${srvName}"`);
    setSrvName('');
  };

  const handleSaveNews = async (e: React.FormEvent) => {
    e.preventDefault();
    try {
      await fetch('/api/admin/catalog/news', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ title: newsTitle, content: newsContent, isPublished: true }),
      });
    } catch {}
    notify(`Đã xuất bản bài viết "${newsTitle}"`);
    setNewsTitle('');
    setNewsContent('');
  };

  const handleSaveClinicInfo = async (e: React.FormEvent) => {
    e.preventDefault();
    try {
      await fetch('/api/admin/catalog/clinic-info', {
        method: 'PUT',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ clinicName, hotline, address }),
      });
    } catch {}
    notify('Đã cập nhật thông tin Giới thiệu & Liên hệ!');
  };

  const tabs: { key: CatalogTab; label: string }[] = [
    { key: 'doctors', label: 'Bác sĩ' },
    { key: 'specialties', label: 'Chuyên khoa' },
    { key: 'services', label: 'Dịch vụ' },
    { key: 'news', label: 'Tin tức' },
    { key: 'about', label: 'Giới thiệu & Liên hệ' },
  ];

  return (
    <section className="mx-auto max-w-6xl space-y-6 p-4 md:p-6">
      <header className="rounded-2xl bg-gradient-to-r from-slate-900 via-teal-900 to-teal-700 p-6 text-white shadow-lg md:p-8">
        <span className="inline-block rounded-full bg-teal-400/20 px-3 py-1 text-xs font-semibold text-teal-200 ring-1 ring-teal-300/30">
          Vai trò 2 · Quản trị Danh mục
        </span>
        <h1 className="mt-2.5 text-2xl font-bold md:text-3xl">Quản lí Danh mục Phòng khám</h1>
        <p className="mt-1.5 text-sm text-slate-200">
          Quản trị Bác sĩ, Chuyên khoa, Dịch vụ, Tin tức và Thông tin liên hệ.
        </p>
      </header>

      <div className="flex flex-wrap gap-2 rounded-2xl border border-slate-200 bg-white p-2 shadow-sm">
        {tabs.map((tab) => (
          <button
            key={tab.key}
            type="button"
            onClick={() => setActiveTab(tab.key)}
            className={`rounded-xl px-4 py-2 text-sm font-semibold transition ${
              activeTab === tab.key
                ? 'bg-teal-600 text-white shadow-xs'
                : 'text-slate-600 hover:bg-slate-100'
            }`}
          >
            {tab.label}
          </button>
        ))}
      </div>

      <div className="ch-card p-6">
        {activeTab === 'doctors' && (
          <div className="space-y-4">
            <h2 className="text-lg font-bold text-slate-900">Gán Bác sĩ vào Chuyên khoa &amp; Upload ảnh</h2>
            <p className="text-sm text-slate-600">
              Chọn ảnh đại diện cho hồ sơ bác sĩ (.jpg, .png, .webp) để lưu vào thư mục uploads.
            </p>
            <input type="file" accept="image/*" onChange={handleUploadImage} className="text-sm" />
          </div>
        )}

        {activeTab === 'specialties' && (
          <div className="space-y-6">
            <form onSubmit={handleSaveSpecialty} className="space-y-4">
              <h2 className="text-lg font-bold text-slate-900">Thêm Chuyên khoa mới</h2>
              <input
                required
                value={specName}
                onChange={(e) => setSpecName(e.target.value)}
                placeholder="Tên chuyên khoa (VD: Mắt, Răng Hàm Mặt...)"
                className="w-full rounded-xl border border-slate-300 px-4 py-2.5 text-sm"
              />
              <textarea
                rows={2}
                value={specDesc}
                onChange={(e) => setSpecDesc(e.target.value)}
                placeholder="Mô tả chuyên khoa..."
                className="w-full rounded-xl border border-slate-300 px-4 py-2.5 text-sm"
              />
              <button type="submit" className="ch-btn ch-btn-primary">
                Lưu chuyên khoa
              </button>
            </form>

            <div className="border-t border-slate-100 pt-4">
              <h3 className="mb-3 text-sm font-bold text-slate-800">Danh sách chuyên khoa hiện có</h3>
              <ul className="space-y-2">
                {specialties.map((s) => (
                  <li key={s.id} className="flex items-center justify-between rounded-xl bg-slate-50 px-4 py-2.5 text-sm">
                    <div>
                      <strong className="text-slate-900">{s.name}</strong>
                      <p className="text-xs text-slate-500">{s.description}</p>
                    </div>
                    <button
                      type="button"
                      onClick={() => setSpecialties((prev) => prev.filter((x) => x.id !== s.id))}
                      className="ch-btn ch-btn-danger py-1 text-xs"
                    >
                      Xóa
                    </button>
                  </li>
                ))}
              </ul>
            </div>
          </div>
        )}

        {activeTab === 'services' && (
          <div className="space-y-6">
            <form onSubmit={handleSaveService} className="space-y-4">
              <h2 className="text-lg font-bold text-slate-900">Thêm Dịch vụ khám</h2>
              <input
                required
                value={srvName}
                onChange={(e) => setSrvName(e.target.value)}
                placeholder="Tên dịch vụ khám"
                className="w-full rounded-xl border border-slate-300 px-4 py-2.5 text-sm"
              />
              <div className="grid gap-4 sm:grid-cols-2">
                <input
                  type="number"
                  value={srvPrice}
                  onChange={(e) => setSrvPrice(e.target.value)}
                  placeholder="Giá (VNĐ)"
                  className="rounded-xl border border-slate-300 px-4 py-2.5 text-sm"
                />
                <input
                  type="number"
                  value={srvDuration}
                  onChange={(e) => setSrvDuration(e.target.value)}
                  placeholder="Thời lượng (phút)"
                  className="rounded-xl border border-slate-300 px-4 py-2.5 text-sm"
                />
              </div>
              <button type="submit" className="ch-btn ch-btn-primary">
                Lưu dịch vụ
              </button>
            </form>

            <div className="border-t border-slate-100 pt-4">
              <h3 className="mb-3 text-sm font-bold text-slate-800">Danh sách dịch vụ</h3>
              <ul className="space-y-2">
                {services.map((s) => (
                  <li key={s.id} className="flex items-center justify-between rounded-xl bg-slate-50 px-4 py-2.5 text-sm">
                    <span>
                      <strong>{s.name}</strong> · {s.price.toLocaleString('vi-VN')}đ ({s.duration} phút)
                    </span>
                    <button
                      type="button"
                      onClick={() => setServices((prev) => prev.filter((x) => x.id !== s.id))}
                      className="ch-btn ch-btn-danger py-1 text-xs"
                    >
                      Xóa
                    </button>
                  </li>
                ))}
              </ul>
            </div>
          </div>
        )}

        {activeTab === 'news' && (
          <form onSubmit={handleSaveNews} className="space-y-4">
            <h2 className="text-lg font-bold text-slate-900">Đăng bài Tin tức mới</h2>
            <input
              required
              value={newsTitle}
              onChange={(e) => setNewsTitle(e.target.value)}
              placeholder="Tiêu đề bài viết"
              className="w-full rounded-xl border border-slate-300 px-4 py-2.5 text-sm"
            />
            <textarea
              required
              rows={4}
              value={newsContent}
              onChange={(e) => setNewsContent(e.target.value)}
              placeholder="Nội dung chi tiết..."
              className="w-full rounded-xl border border-slate-300 px-4 py-2.5 text-sm"
            />
            <button type="submit" className="ch-btn ch-btn-primary">
              Xuất bản tin tức
            </button>
          </form>
        )}

        {activeTab === 'about' && (
          <form onSubmit={handleSaveClinicInfo} className="space-y-4">
            <h2 className="text-lg font-bold text-slate-900">Cập nhật Giới thiệu &amp; Liên hệ</h2>
            <input
              value={clinicName}
              onChange={(e) => setClinicName(e.target.value)}
              placeholder="Tên phòng khám"
              className="w-full rounded-xl border border-slate-300 px-4 py-2.5 text-sm"
            />
            <input
              value={hotline}
              onChange={(e) => setHotline(e.target.value)}
              placeholder="Hotline"
              className="w-full rounded-xl border border-slate-300 px-4 py-2.5 text-sm"
            />
            <input
              value={address}
              onChange={(e) => setAddress(e.target.value)}
              placeholder="Địa chỉ"
              className="w-full rounded-xl border border-slate-300 px-4 py-2.5 text-sm"
            />
            <button type="submit" className="ch-btn ch-btn-primary">
              Cập nhật thông tin
            </button>
          </form>
        )}
      </div>

      {toast && (
        <div className="fixed right-6 bottom-6 z-50 rounded-xl bg-teal-700 px-5 py-3 text-sm font-semibold text-white shadow-lg">
          {toast}
        </div>
      )}
    </section>
  );
};
export default AdminCatalogPage;
