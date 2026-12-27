(function () {
  var app = angular.module('khachSan');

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

  app.controller('DangNhapCtrl', ['$http', '$location', 'phien', 'thongBaoLoi', function ($http, $location, phien, thongBaoLoi) {
    var vm = this;
    if (phien.daDangNhap()) { $location.path('/loai-phong'); return; }

    vm.dangNhap = function (form) {
      if (form.$invalid) { vm.loi = 'Nhập email và mật khẩu.'; return; }
      vm.loi = null;
      vm.dangGui = true;
      $http.post('api/auth/dang-nhap', { email: vm.email, matKhau: vm.matKhau })
        .then(function (res) { phien.luu(res.data); $location.path('/loai-phong'); })
        .catch(function (loi) { vm.loi = thongBaoLoi(loi); })
        .finally(function () { vm.dangGui = false; });
    };
  }]);

  app.controller('NguoiDungCtrl', ['$http', 'thongBaoLoi', function ($http, thongBaoLoi) {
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
