// Một controller dùng chung cho cả 4 trang danh mục
angular.module('khachSan').controller('DanhMucCtrl',
  ['$http', '$route', '$window', 'phien', 'thongBaoLoi', 'ngay', 'DANH_MUC',
  function ($http, $route, $window, phien, thongBaoLoi, ngay, DANH_MUC) {
    var vm = this;
    var ten = $route.current.$$route.danhMuc;
    var c = vm.cauHinh = DANH_MUC[ten];
    var api = 'api/' + ten;

    // Các mảng lựa chọn phải cố định: hàm dùng trong ng-options mà trả mảng mới mỗi lần
    // thì Angular tưởng dữ liệu đổi liên tục
    var RONG = [];
    var TRONG = { giaTri: 'Trong', nhan: 'Trống' };
    var DANG_DON = { giaTri: 'DangDon', nhan: 'Đang dọn' };
    var BAO_TRI = { giaTri: 'BaoTri', nhan: 'Bảo trì' };
    var CHUYEN_DUOC = { Trong: [DANG_DON, BAO_TRI], DangDon: [TRONG, BAO_TRI], BaoTri: [TRONG, DANG_DON] };

    vm.duocThem = phien.coVaiTro(c.them);
    vm.duocSua = phien.coVaiTro(c.sua);
    vm.duocXoa = phien.coVaiTro(c.xoa);
    vm.duocDoiTrangThai = !!c.doiTrangThai && phien.coVaiTro(c.doiTrangThai);
    vm.duocXemLichSu = !!c.lichSu && phien.coVaiTro(c.lichSu);
    vm.coThaoTac = vm.duocSua || vm.duocXoa || vm.duocDoiTrangThai || vm.duocXemLichSu;
    vm.hienNgay = ngay.hienThi;
    vm.loc = {};
    vm.sapXep = null;
    vm.giam = false;
    vm.nguon = {};

    // Ô chọn "Loại phòng" lấy dữ liệu từ API
    if (c.truong.some(function (t) { return t.nguon === 'loaiPhong'; })) {
      $http.get('api/loai-phong', { params: { kichThuoc: 100 } }).then(function (res) {
        vm.nguon.loaiPhong = res.data.duLieu.map(function (l) { return { giaTri: l.id, nhan: l.ten }; });
      });
    }
    vm.luaChon = function (o) { return o.luaChon || vm.nguon[o.nguon] || RONG; };

    vm.hienThi = function (dong, cot) {
      var v = dong[cot.key];
      if (cot.kieu === 'coKhong') return v ? 'Có' : 'Không';
      if (cot.kieu === 'ngay') return ngay.hienThi(v);
      if ((v === null || v === undefined) && cot.neuTrong) return cot.neuTrong;
      if (cot.luaChon) {
        var chon = cot.luaChon.filter(function (x) { return x.giaTri === v; })[0];
        return chon ? chon.nhan : v;
      }
      return v;
    };

    // ----- Danh sách -----
    vm.tai = function (trang) {
      var thamSo = { trang: trang, kichThuoc: 10, tuKhoa: vm.tuKhoa || undefined };
      angular.forEach(vm.loc, function (v, k) { if (v !== null && v !== '') thamSo[k] = v; });
      if (vm.sapXep) { thamSo.sapXep = vm.sapXep; thamSo.giam = vm.giam; }
      vm.loi = null;

      return $http.get(api, { params: thamSo }).then(function (res) {
        var kq = res.data;
        vm.ketQua = kq;
        vm.trang = kq.trang;
        vm.soTrang = Math.max(1, Math.ceil(kq.tongSo / kq.kichThuoc));
        // Vừa xoá dòng cuối của trang cuối thì lùi một trang
        if (!kq.duLieu.length && kq.trang > 1) return vm.tai(vm.soTrang);
      }).catch(function (loi) { vm.loi = thongBaoLoi(loi); });
    };

    vm.doiSapXep = function (cot) {
      if (!cot.sapXep) return;
      vm.giam = vm.sapXep === cot.sapXep ? !vm.giam : false;
      vm.sapXep = cot.sapXep;
      vm.tai(1);
    };

    vm.xoaLoc = function () { vm.loc = {}; vm.tuKhoa = ''; vm.tai(1); };

    // ----- Thêm, sửa -----
    vm.moForm = function (dong) {
      vm.loiForm = null;
      vm.loiTruong = {};
      vm.daGui = false;
      vm.idSua = dong ? dong.id : null;
      if (dong) {
        vm.form = angular.copy(dong);
        c.truong.forEach(function (t) { if (t.kieu === 'date') vm.form[t.key] = ngay.doc(dong[t.key]); });
      } else {
        vm.form = {};
        c.truong.forEach(function (t) { if (t.macDinh !== undefined) vm.form[t.key] = t.macDinh; });
      }
    };
    vm.dong = function () { vm.form = null; };

    vm.luu = function (form) {
      vm.daGui = true;
      vm.loiTruong = {};
      vm.loiForm = null;
      if (form.$invalid) return;

      var duLieu = {};
      c.truong.forEach(function (t) {
        var v = !t.hienKhi || t.hienKhi(vm.form) ? vm.form[t.key] : null;
        if (t.kieu === 'date') v = ngay.viet(v);
        duLieu[t.key] = v === '' || v === undefined ? null : v;   // ô để trống gửi null
      });
      if (vm.form.phienBanDong) duLieu.phienBanDong = vm.form.phienBanDong;

      vm.dangGui = true;
      var gui = vm.idSua ? $http.put(api + '/' + vm.idSua, duLieu) : $http.post(api, duLieu);
      gui.then(function () {
        vm.form = null;
        return vm.tai(vm.idSua ? vm.trang : 1);
      }).catch(function (loi) {
        // Lỗi theo từng ô (server kiểm tra lại) được hiện ngay dưới ô đó
        var errors = (loi.data && loi.data.errors) || {};
        Object.keys(errors).forEach(function (k) {
          vm.loiTruong[k.charAt(0).toLowerCase() + k.slice(1)] = errors[k].join(' ');
        });
        vm.loiForm = thongBaoLoi(loi);
        if (loi.data && loi.data.maLoi === 'LECH_PHIEN_BAN') { vm.form = null; vm.tai(vm.trang).then(function () { vm.loi = thongBaoLoi(loi); }); }
      }).finally(function () { vm.dangGui = false; });
    };

    // ----- Lịch sử phiên bản -----
    vm.xemLichSu = function (dong) {
      vm.loi = null;
      $http.get(api + '/' + dong.id + '/lich-su')
        .then(function (res) { vm.lichSu = { ten: dong.ten, cacBan: res.data }; })
        .catch(function (loi) { vm.loi = thongBaoLoi(loi); });
    };

    // ----- Xoá, đổi trạng thái -----
    function sauThaoTac(yeuCau) {
      yeuCau.then(function () { return vm.tai(vm.trang); })
        .catch(function (loi) { vm.tai(vm.trang).then(function () { vm.loi = thongBaoLoi(loi); }); });
    }

    vm.xoa = function (dong) {
      var nhan = dong.ten || dong.hoTen || dong.soPhong;
      if ($window.confirm('Xoá "' + nhan + '"?')) sauThaoTac($http.delete(api + '/' + dong.id));
    };

    vm.trangThaiChuyenDuoc = function (dong) { return CHUYEN_DUOC[dong.trangThai] || RONG; };

    vm.doiTrangThai = function (dong, trangThai) {
      sauThaoTac($http.patch(api + '/' + dong.id + '/trang-thai',
        { trangThai: trangThai, phienBanDong: dong.phienBanDong }));
    };

    vm.tai(1);
  }]);
