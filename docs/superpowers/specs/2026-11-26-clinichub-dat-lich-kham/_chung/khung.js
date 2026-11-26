/*
 * Dựng sidebar tự động từ window.TAI_LIEU (muc-luc.js) và các mục h2[id], [data-muc][id].
 * Hoạt động trực tiếp qua file:// không cần server hay thư viện ngoài.
 * KHÔNG sửa file này cho riêng một tài liệu.
 */
(function () {
  var aside = document.querySelector('[data-khung-ben]');
  var noiDung = document.querySelector('[data-khung-noi-dung]');
  var tl = window.TAI_LIEU;

  if (!aside || !tl) return;

  var duongDan = window.location.pathname.replace(/\\/g, '/');
  var tenTepHienTai = duongDan.split('/').pop() || 'index.html';
  if (tenTepHienTai === '') tenTepHienTai = 'index.html';

  aside.innerHTML = '';

  var dau = document.createElement('div');
  dau.className = 'ben__dau';

  var tenLink = document.createElement('a');
  tenLink.className = 'ben__ten';
  tenLink.href = 'index.html';
  tenLink.textContent = tl.ten || 'Tài liệu Spec';
  dau.appendChild(tenLink);

  if (tl.phu) {
    var phu = document.createElement('p');
    phu.className = 'ben__phu';
    phu.textContent = tl.phu;
    dau.appendChild(phu);
  }

  var nutMobile = document.createElement('button');
  nutMobile.type = 'button';
  nutMobile.className = 'ben__nut-mobile';
  nutMobile.textContent = '☰ Mục lục tài liệu';
  nutMobile.setAttribute('aria-expanded', 'false');
  dau.appendChild(nutMobile);

  aside.appendChild(dau);

  var nav = document.createElement('nav');
  nav.className = 'ben__nav';
  nav.setAttribute('aria-label', 'Mục lục tài liệu');

  nutMobile.addEventListener('click', function () {
    var mo = nav.classList.toggle('is-open');
    nutMobile.setAttribute('aria-expanded', mo ? 'true' : 'false');
  });

  var ds = null;
  function damBaoDanhSach() {
    if (!ds) {
      ds = document.createElement('ul');
      ds.className = 'ben__ds';
      nav.appendChild(ds);
    }
    return ds;
  }

  var trang = Array.isArray(tl.trang) ? tl.trang : [];
  var danhSachTrangLienKet = [];

  for (var i = 0; i < trang.length; i++) {
    var muc = trang[i];
    if (muc.nhom) {
      var tieuDeNhom = document.createElement('div');
      tieuDeNhom.className = 'ben__nhom';
      tieuDeNhom.textContent = muc.nhom;
      nav.appendChild(tieuDeNhom);
      ds = null;
      continue;
    }

    if (!muc.tep) continue;
    danhSachTrangLienKet.push(muc);

    var ul = damBaoDanhSach();
    var li = document.createElement('li');
    var a = document.createElement('a');
    a.className = 'ben__link';
    a.href = muc.tep;
    a.textContent = muc.ten || muc.tep;

    var laTrangHienTai = muc.tep === tenTepHienTai;
    if (laTrangHienTai) {
      a.classList.add('is-active');
      a.setAttribute('aria-current', 'page');
    }
    li.appendChild(a);

    if (laTrangHienTai && noiDung) {
      var cacMucCon = noiDung.querySelectorAll('h2[id], [data-muc][id]');
      if (cacMucCon.length > 0) {
        var ulCon = document.createElement('ul');
        ulCon.className = 'ben__muc';
        for (var j = 0; j < cacMucCon.length; j++) {
          var el = cacMucCon[j];
          var liCon = document.createElement('li');
          var aCon = document.createElement('a');
          aCon.href = '#' + el.id;
          var nhan = el.getAttribute('data-muc');
          aCon.textContent = nhan ? nhan : el.textContent.trim();
          liCon.appendChild(aCon);
          ulCon.appendChild(liCon);
        }
        li.appendChild(ulCon);
      }
    }

    ul.appendChild(li);
  }

  aside.appendChild(nav);

  // Thêm điều hướng Trang trước / Trang sau ở cuối .trong
  if (noiDung) {
    var trong = noiDung.querySelector('.trong');
    var viTri = -1;
    for (var k = 0; k < danhSachTrangLienKet.length; k++) {
      if (danhSachTrangLienKet[k].tep === tenTepHienTai) {
        viTri = k;
        break;
      }
    }

    if (trong && viTri !== -1) {
      var chan = document.createElement('div');
      chan.className = 'chan-trang';

      var truoc = viTri > 0 ? danhSachTrangLienKet[viTri - 1] : null;
      var sau = viTri < danhSachTrangLienKet.length - 1 ? danhSachTrangLienKet[viTri + 1] : null;

      var oTruoc = document.createElement('div');
      if (truoc) {
        var aTruoc = document.createElement('a');
        aTruoc.href = truoc.tep;
        aTruoc.textContent = '← ' + truoc.ten;
        oTruoc.appendChild(aTruoc);
      }
      chan.appendChild(oTruoc);

      var oSau = document.createElement('div');
      if (sau) {
        var aSau = document.createElement('a');
        aSau.href = sau.tep;
        aSau.textContent = sau.ten + ' →';
        oSau.appendChild(aSau);
      }
      chan.appendChild(oSau);

      trong.appendChild(chan);
    }
  }
})();
