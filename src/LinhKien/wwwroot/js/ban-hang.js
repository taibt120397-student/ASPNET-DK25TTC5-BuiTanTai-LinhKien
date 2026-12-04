/* Chọn sản phẩm khi lập báo giá hoặc lên đơn thay khách.
   - Danh sách dòng hàng nằm trong biến "dong"; khi gửi form được ghi ra ô ẩn #DongJson.
   - Máy chủ không tin giá trị này: mã SP, số lượng, đơn giá được kiểm tra lại, tên/tồn/tiền hàng tính lại ở thủ tục SQL.
   - Nội dung hiển thị luôn đặt bằng textContent (không dùng innerHTML) để tránh chèn mã độc từ tên sản phẩm. */
(function () {
    'use strict';

    var goc = document.getElementById('ban-hang');
    if (!goc) return;

    var form = goc.closest('form');
    var oAn = document.getElementById('DongJson');
    var oTim = document.getElementById('bh-tim');
    var hopKetQua = document.getElementById('bh-ketqua');
    var thanDong = document.getElementById('bh-dong');
    var oLoi = document.getElementById('bh-loi');
    var oGiam = document.getElementById('GiamGia');
    var oPhi = document.getElementById('PhiVanChuyen');
    var nutPhi = document.getElementById('bh-phi-goi-y');

    var urlTim = goc.getAttribute('data-tim-url');
    var phiCoDinh = Number(goc.getAttribute('data-phi-co-dinh')) || 0;
    var nguong = Number(goc.getAttribute('data-nguong')) || 0;
    var kiemTonCung = goc.getAttribute('data-kiem-ton') === 'true';

    var dong = [];
    try {
        var ban = JSON.parse(oAn.value || '[]');
        if (Array.isArray(ban)) dong = ban;
    } catch (e) { dong = []; }
    dong = dong.map(function (d) {
        return {
            sanPhamId: Number(d.sanPhamId) || 0, maSP: String(d.maSP || ''), tenSP: String(d.tenSP || ''),
            soLuong: Math.max(1, parseInt(d.soLuong, 10) || 1), donGia: Number(d.donGia) || 0,
            giaNiemYet: Number(d.giaNiemYet) || 0, ton: Number(d.ton) || 0
        };
    }).filter(function (d) { return d.sanPhamId > 0; });

    // Phí vận chuyển tự gợi ý theo tiền hàng cho đến khi nhân viên tự sửa ô phí.
    // Form có sẵn dòng hàng (sửa báo giá, hoặc hiển thị lại sau khi lỗi) thì giữ nguyên phí đã nhập.
    var phiThuCong = dong.length > 0;

    var dinhDang = new Intl.NumberFormat('vi-VN');
    function vnd(n) { return dinhDang.format(Math.round(n)) + ' ₫'; }
    function so(el) { return el ? (Number(el.value) || 0) : 0; }

    function tao(tag, thuocTinh, chu) {
        var e = document.createElement(tag);
        if (thuocTinh) Object.keys(thuocTinh).forEach(function (k) { e.setAttribute(k, thuocTinh[k]); });
        if (chu !== undefined && chu !== null) e.textContent = chu;
        return e;
    }

    function tienHang() {
        return dong.reduce(function (t, d) { return t + d.soLuong * d.donGia; }, 0);
    }

    function capNhatTong() {
        if (!phiThuCong && oPhi && dong.length > 0) oPhi.value = tienHang() >= nguong ? 0 : phiCoDinh;
        var th = tienHang();
        var giam = so(oGiam), phi = so(oPhi);
        document.getElementById('bh-tien-hang').textContent = vnd(th);
        document.getElementById('bh-giam').textContent = giam > 0 ? '-' + vnd(giam) : vnd(0);
        document.getElementById('bh-phi').textContent = vnd(phi);
        document.getElementById('bh-tong').textContent = vnd(Math.max(0, th - giam + phi));
        if (giam > th) oLoi.textContent = 'Số tiền giảm đang lớn hơn tiền hàng.';
        else if (oLoi.textContent === 'Số tiền giảm đang lớn hơn tiền hàng.') oLoi.textContent = '';
    }

    function capNhatDong(i, hang) {
        var d = dong[i];
        hang.querySelector('[data-tt]').textContent = vnd(d.soLuong * d.donGia);
        var oTon = hang.querySelector('[data-ton]');
        var thieu = d.soLuong > d.ton;
        oTon.className = 'text-center ' + (thieu ? (kiemTonCung ? 'text-danger fw-bold' : 'text-warning fw-bold') : 'text-muted');
        oTon.title = thieu ? (kiemTonCung ? 'Không đủ hàng để tạo đơn' : 'Số lượng báo giá lớn hơn tồn kho hiện tại') : '';
        hang.querySelector('[data-niem-yet]').textContent =
            d.giaNiemYet > 0 && d.giaNiemYet !== d.donGia ? 'Niêm yết: ' + vnd(d.giaNiemYet) : '';
    }

    function ve() {
        thanDong.textContent = '';
        if (dong.length === 0) {
            var tr = tao('tr');
            var td = tao('td', { colspan: '6', 'class': 'text-center text-muted py-3' }, 'Chưa có sản phẩm. Hãy tìm và chọn sản phẩm ở ô phía trên.');
            tr.appendChild(td);
            thanDong.appendChild(tr);
        }
        dong.forEach(function (d, i) {
            var tr = tao('tr');

            var tdTen = tao('td');
            tdTen.appendChild(tao('span', { 'class': 'ma-sp fw-semibold' }, d.maSP));
            tdTen.appendChild(document.createTextNode(' ' + d.tenSP));
            tr.appendChild(tdTen);

            tr.appendChild(tao('td', { 'data-ton': '', 'class': 'text-center' }, String(d.ton)));

            var tdGia = tao('td', { 'class': 'text-end' });
            var oGia = tao('input', { type: 'number', min: '1', step: '1', 'class': 'form-control form-control-sm text-end', 'aria-label': 'Đơn giá' });
            oGia.value = d.donGia;
            oGia.addEventListener('input', function () {
                d.donGia = Math.max(0, Math.round(Number(oGia.value) || 0));
                capNhatDong(i, tr); capNhatTong();
            });
            tdGia.appendChild(oGia);
            tdGia.appendChild(tao('div', { 'data-niem-yet': '', 'class': 'small text-muted' }, ''));
            tr.appendChild(tdGia);

            var tdSl = tao('td');
            var oSl = tao('input', { type: 'number', min: '1', max: '100000', step: '1', 'class': 'form-control form-control-sm text-center', 'aria-label': 'Số lượng' });
            oSl.value = d.soLuong;
            oSl.addEventListener('input', function () {
                d.soLuong = Math.max(1, Math.min(100000, parseInt(oSl.value, 10) || 1));
                capNhatDong(i, tr); capNhatTong();
            });
            tdSl.appendChild(oSl);
            tr.appendChild(tdSl);

            tr.appendChild(tao('td', { 'data-tt': '', 'class': 'text-end fw-semibold' }, ''));

            var tdXoa = tao('td', { 'class': 'text-end' });
            var nutXoa = tao('button', { type: 'button', 'class': 'btn btn-sm btn-outline-danger', 'aria-label': 'Bỏ dòng này', title: 'Bỏ dòng này' }, '×');
            nutXoa.addEventListener('click', function () { dong.splice(i, 1); ve(); });
            tdXoa.appendChild(nutXoa);
            tr.appendChild(tdXoa);

            thanDong.appendChild(tr);
            capNhatDong(i, tr);
        });
        capNhatTong();
    }

    function them(sp) {
        var co = dong.filter(function (d) { return d.sanPhamId === sp.id; })[0];
        if (co) {
            co.soLuong = Math.min(100000, co.soLuong + 1);
            co.ton = sp.ton;
        } else {
            dong.push({ sanPhamId: sp.id, maSP: sp.maSP, tenSP: sp.tenSP, soLuong: 1, donGia: sp.gia, giaNiemYet: sp.gia, ton: sp.ton });
        }
        oLoi.textContent = '';
        ve();
    }

    // ----- Tìm sản phẩm (AJAX, chờ 250 ms sau lần gõ cuối) -----
    var hen = null, lanTim = 0, ketQua = [];
    function dong_hop() { hopKetQua.style.display = 'none'; hopKetQua.textContent = ''; }

    function hienKetQua(ds) {
        ketQua = ds;
        hopKetQua.textContent = '';
        if (ds.length === 0) {
            hopKetQua.appendChild(tao('div', { 'class': 'list-group-item text-muted small' }, 'Không có sản phẩm phù hợp (hoặc sản phẩm đã ngừng bán).'));
        }
        ds.forEach(function (sp) {
            var nut = tao('button', { type: 'button', 'class': 'list-group-item list-group-item-action d-flex justify-content-between gap-2' });
            var trai = tao('span');
            trai.appendChild(tao('span', { 'class': 'ma-sp fw-semibold' }, sp.maSP));
            trai.appendChild(document.createTextNode(' ' + sp.tenSP));
            var phai = tao('span', { 'class': 'text-nowrap small ' + (sp.ton > 0 ? 'text-muted' : 'text-danger') },
                vnd(sp.gia) + ' · tồn ' + sp.ton);
            nut.appendChild(trai);
            nut.appendChild(phai);
            nut.addEventListener('click', function () { them(sp); dong_hop(); oTim.value = ''; oTim.focus(); });
            hopKetQua.appendChild(nut);
        });
        hopKetQua.style.display = 'block';
    }

    oTim.addEventListener('input', function () {
        clearTimeout(hen);
        var k = oTim.value.trim();
        if (k.length < 2) { dong_hop(); return; }
        hen = setTimeout(function () {
            var lan = ++lanTim;
            fetch(urlTim + '?tuKhoa=' + encodeURIComponent(k), { credentials: 'same-origin', headers: { 'Accept': 'application/json' } })
                .then(function (r) { if (!r.ok) throw new Error('http ' + r.status); return r.json(); })
                .then(function (ds) { if (lan === lanTim) hienKetQua(Array.isArray(ds) ? ds : []); })
                .catch(function () { oLoi.textContent = 'Không tìm được sản phẩm lúc này. Hãy thử lại.'; });
        }, 250);
    });

    // Enter trong ô tìm không được gửi form; chọn luôn kết quả đầu tiên
    oTim.addEventListener('keydown', function (e) {
        if (e.key === 'Enter') {
            e.preventDefault();
            if (ketQua.length > 0 && hopKetQua.style.display !== 'none') { them(ketQua[0]); dong_hop(); oTim.value = ''; }
        } else if (e.key === 'Escape') { dong_hop(); }
    });
    document.addEventListener('click', function (e) { if (!goc.contains(e.target)) dong_hop(); });

    // ----- Giảm giá / phí vận chuyển -----
    if (oGiam) oGiam.addEventListener('input', capNhatTong);
    if (oPhi) oPhi.addEventListener('input', function () { phiThuCong = true; capNhatTong(); });
    if (nutPhi && oPhi) {
        nutPhi.addEventListener('click', function () {
            phiThuCong = false;      // bật lại chế độ tự gợi ý
            capNhatTong();
        });
    }

    // ----- Gửi form -----
    form.addEventListener('submit', function (e) {
        if (dong.length === 0) {
            e.preventDefault();
            oLoi.textContent = 'Chưa có sản phẩm nào. Hãy thêm ít nhất một sản phẩm.';
            oTim.focus();
            return;
        }
        oAn.value = JSON.stringify(dong);
    });

    ve();
})();
