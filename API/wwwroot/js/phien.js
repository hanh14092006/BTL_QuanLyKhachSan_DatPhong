// Giữ phiên đăng nhập. localStorage để tải lại trang không bị đăng xuất.
angular.module('khachSan').factory('phien', function () {
  var KHOA = 'khachSan.phien';

  function doc() {
    try { return JSON.parse(localStorage.getItem(KHOA)); } catch (e) { return null; }
  }

  return {
    doc: doc,
    luu: function (ketQua) { localStorage.setItem(KHOA, JSON.stringify(ketQua)); },
    xoa: function () { localStorage.removeItem(KHOA); },
    daDangNhap: function () { return !!doc(); },
    nguoiDung: function () { var p = doc(); return p && p.nguoiDung; },
    coVaiTro: function (cacVaiTro) {
      var p = doc();
      return !!p && cacVaiTro.indexOf(p.nguoiDung.vaiTro) >= 0;
    }
  };
});
