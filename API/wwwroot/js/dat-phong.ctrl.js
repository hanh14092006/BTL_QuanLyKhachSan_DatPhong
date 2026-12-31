(function () {
  var app = angular.module('khachSan');

  app.constant('DAT_PHONG', {
    trangThai: [
      { id: 'ChoXuLy', ten: 'Chờ xử lý' }, { id: 'DaXacNhan', ten: 'Đã xác nhận' },
      { id: 'DaNhanPhong', ten: 'Đã nhận phòng' }, { id: 'DaTraPhong', ten: 'Đã trả phòng' },
      { id: 'DaHuy', ten: 'Đã huỷ' }, { id: 'KhongDen', ten: 'Không đến' }
    ],
    // Trùng với bảng KenhDatPhong
    kenh: [
      { id: 1, ten: 'Trực tiếp' }, { id: 2, ten: 'Điện thoại' }, { id: 3, ten: 'Vãng lai' },
      { id: 4, ten: 'Trang web' }, { id: 5, ten: 'Đại lý' }
    ],
    phuongThuc: [{ id: 'TienMat', ten: 'Tiền mặt' }, { id: 'The', ten: 'Thẻ' }, { id: 'ChuyenKhoan', ten: 'Chuyển khoản' }]
  });

  function tenTheoMa(ds, ma) {
    var x = ds.filter(function (d) { return d.id === ma; })[0];
    return x ? x.ten : ma;
  }

  // Trang danh sách đơn, xem chi tiết, sửa, huỷ
  app.controller('DatPhongCtrl', ['$http', '$location', 'phien', 'thongBaoLoi', 'ngay', 'DAT_PHONG',
    function ($http, $location, phien, thongBaoLoi, ngay, DAT_PHONG) {
      var vm = this;
      vm.ds = DAT_PHONG;
      vm.loc = {};
      vm.hienGio = ngay.hienGio;
      vm.hienNgay = ngay.hienThi;
      vm.tenTrangThai = function (ma) { return tenTheoMa(DAT_PHONG.trangThai, ma); };
      vm.tenPhuongThuc = function (ma) { return tenTheoMa(DAT_PHONG.phuongThuc, ma); };
      vm.duocDat = phien.coVaiTro(['QuanTri', 'LeTan', 'KhachHang']);
      vm.laNhanVien = phien.coVaiTro(['QuanTri', 'LeTan']);

      vm.tai = function (trang) {
        vm.loi = null;
        var l = vm.loc;
        $http.get('api/dat-phong', { params: {
          trang: trang, kichThuoc: 10, tuKhoa: l.tuKhoa || undefined, trangThai: l.trangThai || undefined,
          kenhId: l.kenhId || undefined, tuNgay: ngay.viet(l.tuNgay) || undefined, denNgay: ngay.viet(l.denNgay) || undefined
        } })
          .then(function (res) {
            vm.ketQua = res.data;
            vm.trang = res.data.trang;
            vm.soTrang = Math.max(1, Math.ceil(res.data.tongSo / res.data.kichThuoc));
          })
          .catch(function (loi) { vm.loi = thongBaoLoi(loi); });
      };

      function hien(don) {
        vm.don = don;
        vm.sua = null;
        vm.huy = null;
        vm.conDoiDuoc = vm.duocDat && (don.trangThai === 'ChoXuLy' || don.trangThai === 'DaXacNhan');
      }

      vm.xem = function (id) {
        vm.thongBao = vm.loiDon = null;
        $http.get('api/dat-phong/' + id)
          .then(function (res) { hien(res.data); window.scrollTo(0, 0); })
          .catch(function (loi) { vm.loi = thongBaoLoi(loi); });
      };
      // Phần lưu trú gọi lại sau khi nhận, trả, chuyển phòng hoặc ghi khoản
      vm.capNhat = function (id, thongBao) {
        return $http.get('api/dat-phong/' + id).then(function (res) {
          hien(res.data);
          vm.thongBao = thongBao;
          vm.tai(vm.trang);
        });
      };
      vm.dong = function () { vm.don = null; $location.search('id', null); };

      // ----- Sửa -----
      vm.moSua = function () {
        var d = vm.don, theoGio = d.kieuDat === 'TheoGio';
        var doc = theoGio ? ngay.docGio : ngay.doc;
        vm.huy = null;
        vm.loiDon = vm.thongBao = null;
        vm.sua = {
          theoGio: theoGio, tu: doc(d.ngayNhanPhong), den: doc(d.ngayTraPhong),
          soNguoiLon: d.soNguoiLon, soTreEm: d.soTreEm, ghiChu: d.ghiChu,
          cacPhong: d.cacPhong.map(function (p) {
            return taoDong(p.loaiPhongId, p.phongId, p.phongId ? { id: p.phongId, soPhong: p.soPhong } : null);
          })
        };
        $http.get('api/loai-phong', { params: { kichThuoc: 100 } }).then(function (res) {
          vm.loaiPhong = res.data.duLieu;
          vm.sua.cacPhong.forEach(taiPhong);
        });
      };

      // dsPhong giữ cố định để ng-options không vẽ lại liên tục
      function taoDong(loaiPhongId, phongId, dangGan) {
        return { loaiPhongId: loaiPhongId, phongId: phongId || null, dsPhong: dangGan ? [dangGan] : [] };
      }

      // Chỉ nhân viên được xem danh sách phòng để gán
      function taiPhong(dong) {
        if (!vm.laNhanVien || !dong.loaiPhongId) return;
        $http.get('api/phong', { params: { loaiPhongId: dong.loaiPhongId, kichThuoc: 100, sapXep: 'soPhong' } })
          .then(function (res) {
            dong.dsPhong = res.data.duLieu.filter(function (p) { return p.trangThai !== 'BaoTri'; });
          });
      }

      vm.doiLoai = function (dong) { dong.phongId = null; dong.dsPhong = []; taiPhong(dong); };
      vm.themDong = function () { vm.sua.cacPhong.push(taoDong(null, null)); };
      vm.boDong = function (i) { vm.sua.cacPhong.splice(i, 1); };

      vm.luu = function (form) {
        var s = vm.sua;
        if (form.$invalid || !s.tu || !s.den) { vm.loiDon = 'Điền đủ thời gian, số khách và loại phòng.'; return; }
        var than = {
          ngayNhanPhong: s.theoGio ? ngay.vietGio(s.tu) : ngay.viet(s.tu) + 'T14:00:00+07:00',
          ngayTraPhong: s.theoGio ? ngay.vietGio(s.den) : ngay.viet(s.den) + 'T12:00:00+07:00',
          soNguoiLon: s.soNguoiLon, soTreEm: s.soTreEm || 0, ghiChu: s.ghiChu || null,
          cacPhong: s.cacPhong.map(function (p) { return { loaiPhongId: p.loaiPhongId, phongId: p.phongId || null }; }),
          phienBanDong: vm.don.phienBanDong
        };
        vm.loiDon = null;
        vm.dangGui = true;
        $http.put('api/dat-phong/' + vm.don.id, than)
          .then(function (res) { hien(res.data); vm.thongBao = 'Đã lưu thay đổi.'; vm.tai(vm.trang); })
          .catch(function (loi) { vm.loiDon = thongBaoLoi(loi); })
          .finally(function () { vm.dangGui = false; });
      };

      // ----- Huỷ -----
      vm.moHuy = function () { vm.sua = null; vm.huy = {}; vm.loiDon = vm.thongBao = null; };

      vm.xacNhanHuy = function (form) {
        if (form.$invalid) { vm.loiDon = 'Nhập lý do huỷ.'; return; }
        vm.loiDon = null;
        vm.dangGui = true;
        $http.post('api/dat-phong/' + vm.don.id + '/huy', { lyDo: vm.huy.lyDo })
          .then(function (res) {
            var kq = res.data;
            return $http.get('api/dat-phong/' + kq.id).then(function (r) {
              hien(r.data);
              vm.thongBao = 'Đã huỷ đơn. Phí huỷ: ' + kq.phiHuy.toLocaleString('en-US') +
                ' đ, hoàn lại: ' + kq.tienHoan.toLocaleString('en-US') + ' đ.';
              vm.tai(vm.trang);
            });
          })
          .catch(function (loi) { vm.loiDon = thongBaoLoi(loi); })
          .finally(function () { vm.dangGui = false; });
      };

      vm.tai(1);
      if ($location.search().id) {
        var vuaDat = $location.search().vuaDat;
        $http.get('api/dat-phong/' + $location.search().id).then(function (res) {
          hien(res.data);
          if (vuaDat) vm.thongBao = (res.data.trangThai === 'DaNhanPhong' ? 'Đã nhận phòng' : 'Đặt phòng thành công') + ', mã đơn ' + res.data.ma + '.';
        }).catch(function (loi) { vm.loi = thongBaoLoi(loi); });
      }
    }]);

  // Trang đặt mới: tìm phòng trống -> chọn phòng -> thông tin khách
  app.controller('DatMoiCtrl', ['$http', '$location', 'phien', 'thongBaoLoi', 'ngay', 'DAT_PHONG',
    function ($http, $location, phien, thongBaoLoi, ngay, DAT_PHONG) {
      var vm = this;
      vm.ds = DAT_PHONG;
      vm.laNhanVien = phien.coVaiTro(['QuanTri', 'LeTan']);
      vm.hienGio = ngay.hienGio;

      var homNay = new Date();
      function cong(soNgay) { return new Date(homNay.getFullYear(), homNay.getMonth(), homNay.getDate() + soNgay); }
      vm.tim = { kieuDat: 'TheoDem', tu: cong(1), den: cong(2), soNguoiLon: 2, soTreEm: 0 };
      vm.khach = {};
      vm.don = { kenhId: 1, phuongThucCoc: 'TienMat' };
      vm.chon = [];

      // Khách không đặt trước: đặt và nhận phòng trong một bước
      vm.doiVangLai = function () {
        vm.tim.tu = vm.tim.kieuDat === 'TheoGio' ? null : cong(vm.vangLai ? 0 : 1);
        vm.tim.den = vm.tim.kieuDat === 'TheoGio' ? null : cong(vm.vangLai ? 1 : 2);
        vm.don.kenhId = vm.vangLai ? 3 : 1;
        vm.ketQua = null;
        vm.chon = [];
      };
      vm.giayTo = { loai: 'CCCD', so: '' };
      vm.loaiGiayTo = ['CCCD', 'Hộ chiếu', 'Khác'];

      // Nhận ngay thì chỉ giao được phòng đang Trống
      function locPhongTrong(ketQua) {
        if (!vm.vangLai) return ketQua;
        return $http.get('api/phong', { params: { trangThai: 'Trong', kichThuoc: 100 } }).then(function (res) {
          var trong = {};
          res.data.duLieu.forEach(function (p) { trong[p.id] = true; });
          ketQua.forEach(function (l) { l.phong = l.phong.filter(function (p) { return trong[p.id]; }); });
          return ketQua;
        });
      }

      vm.doiKieu = function () {
        vm.tim.tu = vm.tim.den = null;
        vm.ketQua = null;
        vm.chon = [];
      };

      vm.timPhong = function (form) {
        var t = vm.tim;
        vm.ketQua = null;
        vm.chon = [];
        vm.loiDat = null;
        if (form.$invalid || !t.tu || !t.den) { vm.loi = 'Nhập đủ thời gian và số khách.'; return; }
        var theoGio = t.kieuDat === 'TheoGio';
        // Ghi nhớ điều kiện đã tìm: đơn được đặt đúng theo kết quả đang hiện
        var daTim = {
          kieuDat: t.kieuDat, soNguoiLon: t.soNguoiLon, soTreEm: t.soTreEm || 0,
          tuNgay: theoGio ? ngay.vietGio(t.tu) : ngay.viet(t.tu) + 'T14:00:00+07:00',
          denNgay: theoGio ? ngay.vietGio(t.den) : ngay.viet(t.den) + 'T12:00:00+07:00'
        };
        vm.loi = null;
        $http.get('api/phong-trong', { params: daTim })
          .then(function (res) { return locPhongTrong(res.data); })
          .then(function (ketQua) { vm.daTim = daTim; vm.ketQua = ketQua; })
          .catch(function (loi) { vm.loi = thongBaoLoi(loi); });
      };

      vm.soDaChon = function (loai) {
        return vm.chon.filter(function (c) { return c.loai === loai; }).length;
      };
      vm.them = function (loai) {
        if (vm.soDaChon(loai) < loai.soPhongTrong) vm.chon.push({ loai: loai, phongId: null });
      };
      vm.bo = function (i) { vm.chon.splice(i, 1); };
      vm.tong = function () {
        return vm.chon.reduce(function (s, c) { return s + c.loai.giaTamTinh; }, 0);
      };

      var khoa = null, noiDungCu = null;
      function khoaMoi() { return 'web-' + Date.now().toString(36) + '-' + Math.random().toString(36).slice(2, 12); }

      vm.dat = function (form) {
        if (!vm.chon.length) { vm.loiDat = 'Chọn ít nhất một phòng.'; return; }
        if (form.$invalid) { vm.loiDat = 'Kiểm tra lại thông tin khách và tiền cọc.'; return; }
        var than = {
          kieuDat: vm.daTim.kieuDat, ngayNhanPhong: vm.daTim.tuNgay, ngayTraPhong: vm.daTim.denNgay,
          soNguoiLon: vm.daTim.soNguoiLon, soTreEm: vm.daTim.soTreEm, ghiChu: vm.don.ghiChu || null,
          cacPhong: vm.chon.map(function (c) { return { loaiPhongId: c.loai.loaiPhongId, phongId: c.phongId || null }; })
        };
        if (vm.laNhanVien) {
          than.khachHang = { hoTen: vm.khach.hoTen, soDienThoai: vm.khach.soDienThoai, email: vm.khach.email || null };
          than.kenhId = vm.don.kenhId;
          if (vm.don.tienCoc > 0) {
            than.tienCoc = vm.don.tienCoc;
            than.phuongThucCoc = vm.don.phuongThucCoc;
          }
        }
        var duongDan = 'api/dat-phong';
        if (vm.vangLai) {
          if (vm.chon.some(function (c) { return !c.phongId; })) { vm.loiDat = 'Chọn số phòng cho từng phòng để giao ngay.'; return; }
          duongDan = 'api/nhan-phong-vang-lai';
          than.loaiGiayTo = vm.giayTo.loai;
          than.soGiayTo = vm.giayTo.so;
        }
        // Bấm lại cùng nội dung thì dùng lại khoá, server không tạo đơn thứ hai
        var noiDung = angular.toJson(than);
        if (noiDung !== noiDungCu) { noiDungCu = noiDung; khoa = khoaMoi(); }

        vm.loiDat = null;
        vm.dangGui = true;
        $http.post(duongDan, than, { headers: { 'Idempotency-Key': khoa } })
          .then(function (res) { $location.path('/dat-phong').search({ id: res.data.id, vuaDat: 1 }); })
          .catch(function (loi) { vm.loiDat = thongBaoLoi(loi); })
          .finally(function () { vm.dangGui = false; });
      };
    }]);
})();
