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
