// Nhận phòng, minibar, chuyển phòng, trả phòng (nằm trong khung chi tiết đơn)
angular.module('khachSan').controller('LuuTruCtrl', ['$scope', '$http', 'thongBaoLoi', 'ngay',
  function ($scope, $http, thongBaoLoi, ngay) {
    var lt = this, vm = $scope.vm;
    var homNay = new Date();

    lt.loaiGiayTo = ['CCCD', 'Hộ chiếu', 'Khác'];

    // Mở đơn khác hoặc đơn vừa được tải lại thì làm mới các ô nhập
    $scope.$watch(function () { return vm.don; }, function (don) { if (don) batDau(don); });

    function batDau(don) {
      lt.loi = null;
      lt.giayTo = { loai: 'CCCD', so: '' };
      lt.khoan = { soLuong: 1, ngay: new Date(homNay.getFullYear(), homNay.getMonth(), homNay.getDate()) };
      lt.xoa = null;
      lt.chuyen = {};
      lt.tra = null;

      // Dòng đang giữ phòng đến hết đơn; dòng đã đóng do chuyển phòng không còn ở đây
      lt.dong = don.cacPhong
        .filter(function (p) { return p.dangHoatDong && p.denNgay >= don.ngayTraPhong; })
        .map(function (p) { return { id: p.id, ten: p.tenLoaiPhong, loaiPhongId: p.loaiPhongId, soPhong: p.soPhong, phongId: p.phongId, dsPhong: [] }; });

      if (don.trangThai === 'DaXacNhan') lt.dong.forEach(taiPhongNhan);
      if (don.trangThai === 'DaNhanPhong') {
        taiPhongTrong({}).then(function (ds) { lt.phongChuyen = ds; });
        if (!lt.dichVu) {
          $http.get('api/dich-vu', { params: { kichThuoc: 100, sapXep: 'ten' } }).then(function (res) {
            lt.dichVu = res.data.duLieu.filter(function (d) { return d.dangHoatDong; });
          }).catch(baoLoi);
        }
      }
    }

    function baoLoi(loi) { lt.loi = thongBaoLoi(loi); }

    function taiPhongTrong(them) {
      var thamSo = angular.extend({ trangThai: 'Trong', kichThuoc: 100, sapXep: 'soPhong' }, them);
      return $http.get('api/phong', { params: thamSo }).then(function (res) {
        return res.data.duLieu.map(function (p) {
          return { id: p.id, soPhong: p.soPhong, ten: p.soPhong + ' – ' + p.tenLoaiPhong };
        });
      }).catch(baoLoi);
    }

    function taiPhongNhan(dong) {
      taiPhongTrong({ loaiPhongId: dong.loaiPhongId }).then(function (ds) {
        dong.dsPhong = ds || [];
        // Phòng đã gán mà chưa sẵn sàng thì bắt chọn lại
        if (!dong.dsPhong.some(function (p) { return p.id === dong.phongId; })) dong.phongId = null;
      });
    }

    // Gửi xong thì tải lại đơn; lỗi thì giữ nguyên ô nhập
    function gui(yeuCau, thongBao) {
      lt.loi = vm.thongBao = null;
      lt.dangGui = true;
      yeuCau
        .then(function (res) { return vm.capNhat(vm.don.id, thongBao(res.data)); })
        .catch(baoLoi)
        .finally(function () { lt.dangGui = false; });
    }

    lt.nhanPhong = function (form) {
      if (form.$invalid || lt.dong.some(function (d) { return !d.phongId; })) {
        lt.loi = 'Chọn số phòng cho từng dòng và nhập giấy tờ của khách.';
        return;
      }
      gui($http.post('api/dat-phong/' + vm.don.id + '/nhan-phong', {
        cacPhong: lt.dong.map(function (d) { return { chiTietId: d.id, phongId: d.phongId }; }),
        loaiGiayTo: lt.giayTo.loai, soGiayTo: lt.giayTo.so
      }), function () { return 'Đã nhận phòng.'; });
    };

    lt.themKhoan = function (form) {
      if (form.$invalid) { lt.loi = 'Chọn dịch vụ, số lượng và ngày dùng.'; return; }
      gui($http.post('api/phieu/' + vm.don.phieu.id + '/khoan', {
        dichVuId: lt.khoan.dichVuId, soLuong: lt.khoan.soLuong, ngaySuDung: ngay.viet(lt.khoan.ngay)
      }), function (kq) { return 'Đã ghi ' + tien(kq.thanhTien) + ' vào phiếu.'; });
    };

    lt.cacKhoanXoaDuoc = function () {
      return (vm.don.phieu.cacKhoan || []).filter(function (k) { return k.loaiKhoan !== 'TienPhong'; });
    };
    lt.moXoa = function (k) { lt.xoa = { khoan: k, lyDo: '' }; lt.loi = null; };
    lt.xacNhanXoa = function (form) {
      if (form.$invalid) { lt.loi = 'Nhập lý do xoá.'; return; }
      gui($http({
        method: 'DELETE', url: 'api/phieu/' + vm.don.phieu.id + '/khoan/' + lt.xoa.khoan.id,
        data: { lyDo: lt.xoa.lyDo }, headers: { 'Content-Type': 'application/json' }
      }), function () { return 'Đã xoá khoản khỏi phiếu.'; });
    };

    lt.chuyenPhong = function (form) {
      // Đơn một phòng thì không bắt chọn dòng
      var chiTietId = lt.dong.length === 1 ? lt.dong[0].id : lt.chuyen.chiTietId;
      if (form.$invalid || !chiTietId) { lt.loi = 'Chọn phòng đang ở và phòng mới.'; return; }
      gui($http.post('api/dat-phong/' + vm.don.id + '/chuyen-phong', {
        chiTietId: chiTietId, phongMoiId: lt.chuyen.phongMoiId, lyDo: lt.chuyen.lyDo || null
      }), function () { return 'Đã chuyển phòng. Phòng cũ chuyển sang Đang dọn.'; });
    };

    lt.moTra = function () { lt.tra = {}; lt.loi = vm.thongBao = null; };
    lt.traPhong = function () {
      var t = lt.tra, coPhuThu = t.soTien > 0 || !!t.moTa;
      if (coPhuThu && !(t.soTien > 0 && t.moTa)) { lt.loi = 'Phụ thu cần cả số tiền và nội dung.'; return; }
      gui($http.post('api/dat-phong/' + vm.don.id + '/tra-phong', {
        phuThu: coPhuThu ? { soTien: t.soTien, moTa: t.moTa } : null
      }), function (kq) {
        return 'Đã trả phòng. ' +
          (kq.phuThuTraMuon > 0 ? 'Phụ thu trả muộn ' + tien(kq.phuThuTraMuon) + '. ' : '') +
          'Trước thuế ' + tien(kq.tienTruocThue) + ', VAT ' + kq.thueSuatVat + '% ' + tien(kq.tienVat) +
          ', tổng ' + tien(kq.tongTien) + ', đã thu ' + tien(kq.daThu) + ', ' +
          (kq.soTienConLai >= 0 ? 'còn phải thu ' + tien(kq.soTienConLai) : 'cần hoàn lại khách ' + tien(-kq.soTienConLai)) + '.';
      });
    };

    function tien(so) { return so.toLocaleString('en-US') + ' đ'; }
  }]);
