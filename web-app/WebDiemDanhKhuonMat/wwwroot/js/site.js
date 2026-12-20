// Bật/tắt chế độ tối. Theme ban đầu đã được áp trong <head> (_Layout) để tránh nháy trang.
(function () {
    var nut = document.getElementById('nutCheDoToi');
    if (!nut) return;
    var goc = document.documentElement;
    var heThong = matchMedia('(prefers-color-scheme: dark)');

    function daLuu() {
        try { return localStorage.getItem('theme'); } catch (e) { return null; }
    }

    function ap(theme) {
        goc.dataset.bsTheme = theme;
        var toi = theme === 'dark';
        var nhan = toi ? 'Tắt chế độ tối' : 'Bật chế độ tối';
        nut.setAttribute('aria-pressed', String(toi));
        nut.setAttribute('aria-label', nhan);
        nut.title = nhan;
    }

    ap(goc.dataset.bsTheme === 'dark' ? 'dark' : 'light');

    nut.addEventListener('click', function () {
        var moi = goc.dataset.bsTheme === 'dark' ? 'light' : 'dark';
        try { localStorage.setItem('theme', moi); } catch (e) { }
        ap(moi);
    });

    // Chưa tự chọn lần nào thì đi theo hệ điều hành khi người dùng đổi cài đặt.
    heThong.addEventListener('change', function (e) {
        if (!daLuu()) ap(e.matches ? 'dark' : 'light');
    });
})();

// Bật tooltip của Bootstrap cho mọi phần tử có data-bs-toggle="tooltip"
(function () {
    if (!window.bootstrap) return;
    document.querySelectorAll('[data-bs-toggle="tooltip"]').forEach(function (el) {
        new bootstrap.Tooltip(el);
    });
})();

// Đánh dấu * cho trường bắt buộc: ô nhập có [Required] trong ViewModel sẽ có thuộc tính data-val-required
(function () {
    document.querySelectorAll('[data-val-required]').forEach(function (o) {
        if (!o.id) return;
        var nhan = document.querySelector('label[for="' + o.id + '"]');
        if (nhan) nhan.classList.add('required');
    });
})();

// Hộp xác nhận dùng chung thay cho confirm() của trình duyệt.
// Cách dùng: <form data-confirm="Nội dung hỏi" data-confirm-ok="Xóa" data-confirm-title="Xóa lớp?">
// Thêm data-confirm-safe nếu không phải thao tác xóa (nút xác nhận màu cam thay vì đỏ).
(function () {
    var hop = document.getElementById('hopXacNhan');
    if (!hop || !window.bootstrap) return;
    var modal = new bootstrap.Modal(hop);
    var tieuDe = document.getElementById('hopXacNhanTieuDe');
    var noiDung = document.getElementById('hopXacNhanNoiDung');
    var icon = document.getElementById('hopXacNhanIcon');
    var nutDongY = document.getElementById('hopXacNhanDongY');
    var formCho = null;

    document.addEventListener('submit', function (e) {
        var form = e.target;
        if (!form.dataset || !form.dataset.confirm) return;
        if (form.dataset.daXacNhan === '1') return;    // đã đồng ý, cho gửi
        e.preventDefault();
        formCho = form;
        var anToan = form.hasAttribute('data-confirm-safe');
        tieuDe.textContent = form.dataset.confirmTitle || 'Xác nhận thao tác';
        noiDung.textContent = form.dataset.confirm;
        nutDongY.textContent = form.dataset.confirmOk || 'Xác nhận';
        nutDongY.className = anToan ? 'btn btn-primary' : 'btn btn-danger';
        icon.className = anToan ? 'ico neutral' : 'ico';
        modal.show();
    }, true);

    nutDongY.addEventListener('click', function () {
        if (!formCho) return;
        formCho.dataset.daXacNhan = '1';
        nutDongY.disabled = true;
        formCho.submit();
    });

    hop.addEventListener('hidden.bs.modal', function () {
        formCho = null;
        nutDongY.disabled = false;
    });
})();
