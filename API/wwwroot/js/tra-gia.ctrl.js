angular.module('khachSan').controller('TraGiaCtrl', ['$http', 'thongBaoLoi', 'ngay', function ($http, thongBaoLoi, ngay) {
  var vm = this;
  vm.hienNgay = ngay.hienThi;
  vm.kieuGia = 'TheoDem';

  $http.get('api/loai-phong', { params: { kichThuoc: 100 } })
    .then(function (res) { vm.loaiPhong = res.data.duLieu; })
    .catch(function (loi) { vm.loi = thongBaoLoi(loi); });

  // Đổi cách tính thì ô ngày đổi kiểu, xoá giá trị và kết quả cũ
  vm.doiKieu = function () { vm.tuNgay = vm.denNgay = null; vm.ketQua = null; vm.loi = null; };

  vm.tra = function (form) {
    vm.ketQua = null;
    if (form.$invalid || !vm.tuNgay || !vm.denNgay) { vm.loi = 'Chọn loại phòng và nhập đủ thời gian.'; return; }
    vm.loi = null;
    var viet = vm.kieuGia === 'TheoGio' ? ngay.vietGio.bind(ngay) : ngay.viet;
    $http.get('api/bang-gia/tra-gia', { params: {
      loaiPhongId: vm.loaiPhongId, kieuGia: vm.kieuGia, tuNgay: viet(vm.tuNgay), denNgay: viet(vm.denNgay)
    } })
      .then(function (res) { vm.ketQua = res.data; })
      .catch(function (loi) { vm.loi = thongBaoLoi(loi); });
  };
}]);
