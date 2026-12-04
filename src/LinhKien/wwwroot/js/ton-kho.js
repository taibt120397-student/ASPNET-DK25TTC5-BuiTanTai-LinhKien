// Nốt đỏ số yêu cầu nhập hàng trên menu và popup thông báo cho Thu mua / Kiểm kho.
// Trình duyệt hỏi máy chủ mỗi 20 giây (không dùng kết nối giữ liên tục).
(function () {
    'use strict';

    var badges = document.querySelectorAll('.js-tonkho-dem');
    if (!badges.length) return;
    var userId = badges[0].dataset.user || 'anon';
    var KEY = 'tonkho_thongbao_' + userId;
    var CHU_KY = 20000;

    function capNhatBadge(n) {
        Array.prototype.forEach.call(badges, function (b) {
            b.textContent = n;
            b.classList.toggle('d-none', !(n > 0));
        });
    }

    function daBao(khoa) { try { return localStorage.getItem(KEY) === khoa; } catch (e) { return false; } }
    function ghiNho(khoa) { try { localStorage.setItem(KEY, khoa); } catch (e) { } }

    function hienPopup(tb) {
        if (!window.bootstrap || !window.bootstrap.Modal) return;
        if (document.querySelector('.modal.show')) return;           // đang có hộp thoại khác thì để lần sau
        if (!tb.url || tb.url.charAt(0) !== '/') return;             // chỉ nhận đường dẫn trong chính website

        var wrap = document.createElement('div');
        wrap.className = 'modal fade';
        wrap.tabIndex = -1;
        wrap.setAttribute('aria-hidden', 'true');
        wrap.innerHTML =
            '<div class="modal-dialog modal-dialog-centered"><div class="modal-content">' +
            '<div class="modal-header"><h5 class="modal-title"></h5>' +
            '<button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Đóng"></button></div>' +
            '<div class="modal-body"></div>' +
            '<div class="modal-footer"><button type="button" class="btn btn-outline-secondary" data-bs-dismiss="modal">Để sau</button>' +
            '<a class="btn btn-primary btn-xem">Xem yêu cầu</a></div></div></div>';
        wrap.querySelector('.modal-title').textContent = tb.tieuDe;      // textContent: không chèn HTML từ máy chủ
        wrap.querySelector('.modal-body').textContent = tb.noiDung;
        wrap.querySelector('.btn-xem').href = tb.url;
        document.body.appendChild(wrap);

        var m = new window.bootstrap.Modal(wrap);
        wrap.addEventListener('hidden.bs.modal', function () { wrap.remove(); });
        m.show();
        ghiNho(tb.khoa);
    }

    function hoi() {
        if (document.hidden) return;
        fetch('/ton-kho/thong-bao', { credentials: 'same-origin', headers: { 'Accept': 'application/json' } })
            .then(function (r) { return r.ok ? r.json() : null; })
            .then(function (d) {
                if (!d) return;
                capNhatBadge(d.soCanXuLy);
                if (d.thongBao && !daBao(d.thongBao.khoa) && d.soCanXuLy > 0) hienPopup(d.thongBao);
            })
            .catch(function () { });
    }

    hoi();
    setInterval(hoi, CHU_KY);
    document.addEventListener('visibilitychange', function () { if (!document.hidden) hoi(); });
})();
