(function () {
  var app = angular.module('khachSan');

  // Đổi lỗi ProblemDetails của API thành một câu để hiện lên màn hình
  function thongBaoLoi(loi) {
    if (loi.status === 429) return 'Bạn thao tác quá nhanh, hãy đợi một phút.';
    var d = loi.data || {};
    if (d.errors) return Object.keys(d.errors).map(function (k) { return d.errors[k].join(' '); }).join(' ');
    return d.detail || 'Không kết nối được máy chủ. Vui lòng thử lại.';
  }

  app.controller('MenuCtrl', ['$http', '$location', 'phien', function ($http, $location, phien) {
    var menu = this;
    menu.phien = phien;
    menu.dangO = function (duongDan) { return $location.path() === duongDan; };
    menu.dangXuat = function () {
      var p = phien.doc();
      // Thu hồi token trên server; dù lỗi vẫn đăng xuất ở máy này
      $http.post('api/auth/dang-xuat', { refreshToken: p.refreshToken }).finally(function () {
        phien.xoa();
        $location.path('/dang-nhap');
      });
    };
  }]);

  app.controller('DangNhapCtrl', ['$http', '$location', 'phien', function ($http, $location, phien) {
    var vm = this;
    if (phien.daDangNhap()) { $location.path('/'); return; }

    vm.dangNhap = function (form) {
      if (form.$invalid) { vm.loi = 'Nhập email và mật khẩu.'; return; }
      vm.loi = null;
      vm.dangGui = true;
      $http.post('api/auth/dang-nhap', { email: vm.email, matKhau: vm.matKhau })
        .then(function (res) { phien.luu(res.data); $location.path('/'); })
        .catch(function (loi) { vm.loi = thongBaoLoi(loi); })
        .finally(function () { vm.dangGui = false; });
    };
  }]);

  app.controller('TrangChuCtrl', ['$http', function ($http) {
    var vm = this;
    $http.get('api/loai-phong', { params: { kichThuoc: 100 } })
      .then(function (res) { vm.loaiPhong = res.data.duLieu; })
      .catch(function (loi) { vm.loi = thongBaoLoi(loi); });
  }]);

  app.controller('NguoiDungCtrl', ['$http', function ($http) {
    var vm = this;
    vm.trang = 1;
    vm.tai = function (trang) {
      vm.loi = null;
      $http.get('api/nguoi-dung', { params: { trang: trang, kichThuoc: 10, tuKhoa: vm.tuKhoa || undefined } })
        .then(function (res) {
          vm.ketQua = res.data;
          vm.trang = res.data.trang;
          vm.soTrang = Math.max(1, Math.ceil(res.data.tongSo / res.data.kichThuoc));
        })
        .catch(function (loi) { vm.loi = thongBaoLoi(loi); });
    };
    vm.tai(1);
  }]);
})();
