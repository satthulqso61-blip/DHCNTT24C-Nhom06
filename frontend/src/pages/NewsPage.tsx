import React, { useEffect, useMemo, useState } from 'react';

export interface NewsArticleItem {
  id: number;
  category?: string;
  author?: string;
  readTime?: string;
  title: string;
  summary: string;
  content: string;
  thumbnailUrl: string;
  publishedAt: string;
}

const FALLBACK_NEWS: NewsArticleItem[] = [
  {
    id: 1,
    category: 'Cẩm nang sức khỏe',
    author: 'BS.CKII Nguyễn Minh Tuấn',
    readTime: '4 phút đọc',
    title: '5 dấu hiệu cảnh báo tăng huyết áp bạn không nên bỏ qua',
    summary: 'Đo huyết áp định kỳ giúp phát hiện sớm nguy cơ đột quỵ và bệnh tim mạch.',
    content:
      'Tăng huyết áp thường diễn tiến âm thầm không triệu chứng rõ ràng. Người trưởng thành trên 30 tuổi nên kiểm tra huyết áp ít nhất mỗi 6 tháng, giảm muối xuống dưới 5g/ngày, duy trì vận động tối thiểu 30 phút mỗi ngày và tái khám đúng hẹn với bác sĩ chuyên khoa Tim mạch.',
    thumbnailUrl: 'https://images.unsplash.com/photo-1576091160399-112ba8d25d1d?auto=format&fit=crop&w=600&q=80',
    publishedAt: '2026-12-10',
  },
  {
    id: 2,
    category: 'Phòng bệnh',
    author: 'ThS.BS Trần Thảo Vy',
    readTime: '3 phút đọc',
    title: 'Lịch tiêm chủng và chăm sóc hô hấp cho trẻ mùa giao mùa',
    summary: 'Hướng dẫn phụ huynh phòng ngừa cảm cúm và giữ ấm đường hô hấp đúng cách.',
    content:
      'Thời điểm giao mùa dễ làm tăng nguy cơ viêm tiểu phế quản và cúm mùa ở trẻ nhỏ. Phụ huynh cần đảm bảo trẻ uống đủ nước, giữ vệ sinh mũi họng bằng nước muối sinh lý, tránh thay đổi nhiệt độ đột ngột và hoàn thành các mũi tiêm nhắc lại theo khuyến cáo của bác sĩ Nhi khoa.',
    thumbnailUrl: 'https://images.unsplash.com/photo-1584515933487-779824d29309?auto=format&fit=crop&w=600&q=80',
    publishedAt: '2026-12-08',
  },
  {
    id: 3,
    category: 'Thông báo phòng khám',
    author: 'Ban Quản trị ClinicHub',
    readTime: '2 phút đọc',
    title: 'ClinicHub chính thức ra mắt quy trình đặt lịch khám trực tuyến',
    summary: 'Giảm thời gian chờ đợi tại quầy với mã QR check-in nhanh chóng.',
    content:
      'Bệnh nhân có thể lựa chọn bác sĩ, khung giờ phù hợp ngay trên hệ thống ClinicHub và nhận phiếu QR xác nhận tức thì, giúp rút ngắn thời gian làm thủ tục tại quầy tiếp nhận xuống dưới 1 phút.',
    thumbnailUrl: 'https://images.unsplash.com/photo-1519494026892-80bbd2d6fd0d?auto=format&fit=crop&w=600&q=80',
    publishedAt: '2026-12-05',
  },
  {
    id: 4,
    category: 'Cẩm nang sức khỏe',
    author: 'TS.BS Lê Hoàng Nam',
    readTime: '5 phút đọc',
    title: 'Hướng dẫn chuẩn bị trước khi đi khám sức khỏe tổng quát',
    summary: 'Những lưu ý về ăn uống, giấc ngủ và giấy tờ giúp kết quả xét nghiệm chính xác nhất.',
    content:
      'Để kết quả xét nghiệm đường huyết, mỡ máu và siêu âm ổ bụng đạt độ chính xác cao nhất, bạn nên nhịn ăn từ 6-8 tiếng trước giờ khám, ngủ đủ giấc, mặc trang phục rộng rãi và mang theo đơn thuốc đang sử dụng.',
    thumbnailUrl: 'https://images.unsplash.com/photo-1579684385127-1ef15d508118?auto=format&fit=crop&w=600&q=80',
    publishedAt: '2026-12-02',
  },
  {
    id: 5,
    category: 'Phòng bệnh',
    author: 'BS.CKI Phạm Ngọc Lan',
    readTime: '3 phút đọc',
    title: 'Cách phục hồi hàng rào bảo vệ da khi thời tiết hanh khô',
    summary: 'Chọn sữa rửa mặt dịu nhẹ và dưỡng ẩm đúng cách giúp giảm kích ứng da.',
    content:
      'Thời tiết hanh khô dễ khiến da mất nước, bong tróc và bùng phát viêm da cơ địa. Hãy ưu tiên sản phẩm làm sạch không chứa cồn khô, bôi kem dưỡng ẩm chứa Ceramide ngay sau khi rửa mặt và sử dụng kem chống nắng phổ rộng mỗi sáng.',
    thumbnailUrl: 'https://images.unsplash.com/photo-1556228578-0d85b1a4d571?auto=format&fit=crop&w=600&q=80',
    publishedAt: '2026-11-28',
  },
  {
    id: 6,
    category: 'Thông báo phòng khám',
    author: 'Ban Quản trị ClinicHub',
    readTime: '2 phút đọc',
    title: 'Lịch làm việc dịp lễ cuối năm & Kênh tư vấn trực tuyến 24/7',
    summary: 'Thông báo khung giờ tiếp nhận bệnh nhân và đường dây nóng hỗ trợ khẩn cấp.',
    content:
      'Phòng khám ClinicHub vẫn duy trì hoạt động khám ngoài giờ vào sáng Chủ nhật từ 08:00 đến 12:00 nhằm phục vụ nhu cầu khám chữa bệnh của người dân bận rộn trong tuần.',
    thumbnailUrl: 'https://images.unsplash.com/photo-1538108149393-fbbd81895907?auto=format&fit=crop&w=600&q=80',
    publishedAt: '2026-11-24',
  },
];

export const NewsPage: React.FC = () => {
  const [articles, setArticles] = useState<NewsArticleItem[]>(FALLBACK_NEWS);
  const [category, setCategory] = useState<string>('Tất cả');
  const [activeArticle, setActiveArticle] = useState<NewsArticleItem | null>(null);

  useEffect(() => {
    let mounted = true;
    fetch('/api/news')
      .then((res) => (res.ok ? res.json() : null))
      .then((data) => {
        if (mounted && Array.isArray(data) && data.length > 0) {
          setArticles(data);
        }
      })
      .catch(() => {});
    return () => {
      mounted = false;
    };
  }, []);

  const categories = ['Tất cả', 'Cẩm nang sức khỏe', 'Phòng bệnh', 'Thông báo phòng khám'];

  const filtered = useMemo(() => {
    if (category === 'Tất cả') return articles;
    return articles.filter((a) => (a.category || 'Cẩm nang sức khỏe') === category);
  }, [articles, category]);

  return (
    <section className="mx-auto max-w-6xl space-y-6 p-4 md:p-6">
      <header className="rounded-2xl bg-gradient-to-r from-slate-900 via-teal-900 to-teal-700 p-6 text-white shadow-lg md:p-8">
        <span className="inline-block rounded-full bg-teal-400/20 px-3 py-1 text-xs font-semibold text-teal-200 ring-1 ring-teal-300/30">
          Vai trò 2 · Tin tức &amp; Cẩm nang y tế
        </span>
        <h1 className="mt-2.5 text-2xl font-bold md:text-3xl">Tin tức &amp; Cẩm nang sức khỏe</h1>
        <p className="mt-1.5 text-sm text-slate-200">
          Cập nhật thông báo phòng khám và kiến thức y khoa chính thống từ đội ngũ bác sĩ ClinicHub.
        </p>
      </header>

      <div className="flex flex-wrap gap-2">
        {categories.map((cat) => (
          <button
            key={cat}
            type="button"
            onClick={() => setCategory(cat)}
            className={`rounded-full px-4 py-2 text-xs font-semibold transition ${
              category === cat
                ? 'bg-teal-600 text-white shadow-xs'
                : 'border border-slate-200 bg-white text-slate-600 hover:bg-slate-50'
            }`}
          >
            {cat}
          </button>
        ))}
      </div>

      <div className="grid gap-5 md:grid-cols-3">
        {filtered.map((item) => (
          <article key={item.id} className="ch-card flex flex-col overflow-hidden">
            <img
              src={item.thumbnailUrl}
              alt={item.title}
              className="h-44 w-full object-cover"
            />
            <div className="flex flex-1 flex-col justify-between p-5">
              <div>
                <div className="flex items-center justify-between text-xs">
                  <span className="font-semibold text-teal-700">
                    {item.category || 'Cẩm nang sức khỏe'}
                  </span>
                  <span className="text-slate-400">
                    {new Date(item.publishedAt).toLocaleDateString('vi-VN')}
                  </span>
                </div>
                <h3 className="mt-2 text-base font-bold text-slate-900">{item.title}</h3>
                <p className="mt-2 line-clamp-3 text-sm text-slate-600">{item.summary}</p>
              </div>
              <button
                type="button"
                className="ch-btn ch-btn-outline mt-4 w-full"
                onClick={() => setActiveArticle(item)}
              >
                Đọc bài viết
              </button>
            </div>
          </article>
        ))}
      </div>

      {activeArticle && (
        <div
          className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/50 p-4 backdrop-blur-xs"
          onClick={() => setActiveArticle(null)}
        >
          <div
            className="max-h-[85vh] w-full max-w-2xl overflow-y-auto rounded-2xl bg-white p-6 shadow-2xl"
            onClick={(e) => e.stopPropagation()}
          >
            <img
              src={activeArticle.thumbnailUrl}
              alt={activeArticle.title}
              className="h-56 w-full rounded-xl object-cover"
            />
            <div className="mt-4 flex flex-wrap items-center gap-3 text-xs text-slate-500">
              <span className="rounded-full bg-teal-50 px-2.5 py-1 font-semibold text-teal-700">
                {activeArticle.category || 'Cẩm nang sức khỏe'}
              </span>
              <span>Ngày đăng: {new Date(activeArticle.publishedAt).toLocaleDateString('vi-VN')}</span>
              {activeArticle.author && <span>· Tác giả: {activeArticle.author}</span>}
              {activeArticle.readTime && <span>· {activeArticle.readTime}</span>}
            </div>
            <h2 className="mt-2 text-2xl font-bold text-slate-900">{activeArticle.title}</h2>
            <p className="mt-3 leading-relaxed text-slate-700">{activeArticle.content}</p>
            <div className="mt-6 flex justify-end">
              <button
                type="button"
                className="ch-btn ch-btn-primary"
                onClick={() => setActiveArticle(null)}
              >
                Đóng
              </button>
            </div>
          </div>
        </div>
      )}
    </section>
  );
};
export default NewsPage;
