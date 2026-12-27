// Khai báo ứng dụng và điều hướng (routing)
angular.module('khachSan', ['ngRoute'])
  .config(['$routeProvider', '$httpProvider', function ($routeProvider, $httpProvider) {
    function trangDanhMuc(ten, vaiTro) {
      return { templateUrl: 'views/danh-muc.html', controller: 'DanhMucCtrl', controllerAs: 'vm', danhMuc: ten, vaiTro: vaiTro };
    }

    $routeProvider
      .when('/dang-nhap', { templateUrl: 'views/dang-nhap.html', controller: 'DangNhapCtrl', controllerAs: 'vm', congKhai: true })
      .when('/loai-phong', trangDanhMuc('loai-phong'))
      .when('/phong', trangDanhMuc('phong', ['QuanTri', 'LeTan', 'KeToan']))
      .when('/dich-vu', trangDanhMuc('dich-vu', ['QuanTri', 'LeTan', 'KeToan']))
      .when('/khach-hang', trangDanhMuc('khach-hang'))
      .when('/bang-gia', trangDanhMuc('bang-gia', ['QuanTri', 'LeTan', 'KeToan']))
      .when('/dat-phong', { templateUrl: 'views/dat-phong.html', controller: 'DatPhongCtrl', controllerAs: 'vm', reloadOnSearch: false })
      .when('/dat-phong-moi', { templateUrl: 'views/dat-phong-moi.html', controller: 'DatMoiCtrl', controllerAs: 'vm', vaiTro: ['QuanTri', 'LeTan', 'KhachHang'] })
      .when('/tra-gia', { templateUrl: 'views/tra-gia.html', controller: 'TraGiaCtrl', controllerAs: 'vm' })
      .when('/nguoi-dung', { templateUrl: 'views/nguoi-dung.html', controller: 'NguoiDungCtrl', controllerAs: 'vm', vaiTro: ['QuanTri'] })
      .otherwise('/loai-phong');

    $httpProvider.interceptors.push('tokenInterceptor');
  }])

  // Chặn trước khi chuyển trang. Đây chỉ để tiện cho người dùng;
  // quyền thật sự do API kiểm tra (401/403).
  .run(['$rootScope', '$location', 'phien', function ($rootScope, $location, phien) {
    $rootScope.$on('$routeChangeStart', function (suKien, tiepTheo) {
      var route = tiepTheo.$$route || {};
      if (!route.congKhai && !phien.daDangNhap()) {
        suKien.preventDefault();
        $location.path('/dang-nhap');
      } else if (route.vaiTro && !phien.coVaiTro(route.vaiTro)) {
        suKien.preventDefault();
        $location.path('/loai-phong');
      }
    });
  }]);
