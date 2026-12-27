// Mỗi danh mục chỉ khác nhau ở cấu hình: cột, bộ lọc, ô nhập và vai trò được làm gì.
(function () {
  var TAT_CA = ['QuanTri', 'LeTan', 'KeToan', 'KhachHang'];
  var NHAN_VIEN = ['QuanTri', 'LeTan', 'KeToan'];
  var SO_DIEN_THOAI = /^[0-9+ ]*$/;

  var NHOM_DICH_VU = [
    { giaTri: 'Minibar', nhan: 'Minibar' }, { giaTri: 'DichVu', nhan: 'Dịch vụ' }, { giaTri: 'PhuThu', nhan: 'Phụ thu' }];
  var TRANG_THAI = [
    { giaTri: 'Trong', nhan: 'Trống' }, { giaTri: 'DangO', nhan: 'Đang ở' },
    { giaTri: 'DangDon', nhan: 'Đang dọn' }, { giaTri: 'BaoTri', nhan: 'Bảo trì' }];

  var KIEU_GIA = [{ giaTri: 'TheoDem', nhan: 'Theo đêm' }, { giaTri: 'TheoGio', nhan: 'Theo giờ' }];
  var THU = [
    { giaTri: 1, nhan: 'Thứ Hai' }, { giaTri: 2, nhan: 'Thứ Ba' }, { giaTri: 3, nhan: 'Thứ Tư' },
    { giaTri: 4, nhan: 'Thứ Năm' }, { giaTri: 5, nhan: 'Thứ Sáu' }, { giaTri: 6, nhan: 'Thứ Bảy' },
    { giaTri: 7, nhan: 'Chủ nhật' }];
  function theoGio(form) { return form.kieuGia === 'TheoGio'; }

  angular.module('khachSan').constant('DANH_MUC', {
    'bang-gia': {
      tieuDe: 'Bảng giá', xem: NHAN_VIEN, them: ['QuanTri'], sua: ['QuanTri'], xoa: ['QuanTri'],
      lichSu: ['QuanTri', 'KeToan'],
      cot: [
        { key: 'ten', nhan: 'Tên', sapXep: 'ten' },
        { key: 'tenLoaiPhong', nhan: 'Loại phòng' },
        { key: 'kieuGia', nhan: 'Kiểu', luaChon: KIEU_GIA },
        { key: 'thuTrongTuan', nhan: 'Thứ', luaChon: THU, neuTrong: 'Mọi ngày' },
        { key: 'ngayBatDau', nhan: 'Từ ngày', sapXep: 'ngayBatDau', kieu: 'ngay' },
        { key: 'ngayKetThuc', nhan: 'Đến ngày', kieu: 'ngay' },
        { key: 'doUuTien', nhan: 'Ưu tiên', sapXep: 'doUuTien' },
        { key: 'gia', nhan: 'Giá (đ)', sapXep: 'gia', kieu: 'tien' },
        { key: 'dangHoatDong', nhan: 'Đang dùng', kieu: 'coKhong' }],
      loc: [
        { key: 'loaiPhongId', nhan: 'Loại phòng', kieu: 'select', nguon: 'loaiPhong' },
        { key: 'kieuGia', nhan: 'Kiểu', kieu: 'select', luaChon: KIEU_GIA }],
      truong: [
        { key: 'ten', nhan: 'Tên', batBuoc: true, dai: 100 },
        { key: 'loaiPhongId', nhan: 'Loại phòng', kieu: 'select', nguon: 'loaiPhong', batBuoc: true },
        { key: 'kieuGia', nhan: 'Kiểu giá', kieu: 'select', luaChon: KIEU_GIA, batBuoc: true, macDinh: 'TheoDem' },
        { key: 'gia', nhan: 'Giá một đêm / giờ đầu (đ)', kieu: 'number', batBuoc: true, min: 0, max: 1000000000 },
        { key: 'giaGioThem', nhan: 'Giá mỗi giờ thêm (đ)', kieu: 'number', batBuoc: true, min: 0, max: 1000000000, hienKhi: theoGio },
        { key: 'thuTrongTuan', nhan: 'Thứ trong tuần', kieu: 'select', luaChon: THU, trong: 'Mọi ngày' },
        { key: 'ngayBatDau', nhan: 'Mùa: từ ngày', kieu: 'date' },
        { key: 'ngayKetThuc', nhan: 'Mùa: đến ngày', kieu: 'date' },
        { key: 'doUuTien', nhan: 'Độ ưu tiên', kieu: 'number', batBuoc: true, min: 0, max: 1000, macDinh: 0 },
        { key: 'dangHoatDong', nhan: 'Đang dùng', kieu: 'checkbox', macDinh: true }]
    },
    'loai-phong': {
      tieuDe: 'Loại phòng', xem: TAT_CA, them: ['QuanTri'], sua: ['QuanTri'], xoa: ['QuanTri'],
      cot: [
        { key: 'ten', nhan: 'Tên', sapXep: 'ten' },
        { key: 'soNguoiLonToiDa', nhan: 'Người lớn', sapXep: 'soNguoiLonToiDa' },
        { key: 'soTreEmToiDa', nhan: 'Trẻ em' },
        { key: 'giaCoBan', nhan: 'Giá cơ bản (đ)', sapXep: 'giaCoBan', kieu: 'tien' },
        { key: 'tienNghi', nhan: 'Tiện nghi' }],
      loc: [{ key: 'soNguoi', nhan: 'Số người lớn từ', kieu: 'number' }],
      truong: [
        { key: 'ten', nhan: 'Tên', batBuoc: true, dai: 100 },
        { key: 'giaCoBan', nhan: 'Giá cơ bản (đ)', kieu: 'number', batBuoc: true, min: 0, max: 1000000000, macDinh: 0 },
        { key: 'soNguoiLonToiDa', nhan: 'Người lớn tối đa', kieu: 'number', batBuoc: true, min: 1, max: 20, macDinh: 2 },
        { key: 'soTreEmToiDa', nhan: 'Trẻ em tối đa', kieu: 'number', batBuoc: true, min: 0, max: 20, macDinh: 0 },
        { key: 'tienNghi', nhan: 'Tiện nghi', dai: 500 },
        { key: 'moTa', nhan: 'Mô tả', kieu: 'textarea', dai: 500 }]
    },
    'phong': {
      tieuDe: 'Phòng', xem: NHAN_VIEN, them: ['QuanTri'], sua: ['QuanTri'], xoa: ['QuanTri'],
      doiTrangThai: ['QuanTri', 'LeTan'],
      cot: [
        { key: 'soPhong', nhan: 'Số phòng', sapXep: 'soPhong' },
        { key: 'tang', nhan: 'Tầng', sapXep: 'tang' },
        { key: 'tenLoaiPhong', nhan: 'Loại phòng' },
        { key: 'trangThai', nhan: 'Trạng thái', sapXep: 'trangThai', luaChon: TRANG_THAI },
        { key: 'ghiChu', nhan: 'Ghi chú' }],
      loc: [
        { key: 'tang', nhan: 'Tầng', kieu: 'number' },
        { key: 'loaiPhongId', nhan: 'Loại phòng', kieu: 'select', nguon: 'loaiPhong' },
        { key: 'trangThai', nhan: 'Trạng thái', kieu: 'select', luaChon: TRANG_THAI }],
      truong: [
        { key: 'soPhong', nhan: 'Số phòng', batBuoc: true, dai: 10 },
        { key: 'tang', nhan: 'Tầng', kieu: 'number', batBuoc: true, min: 0, max: 100 },
        { key: 'loaiPhongId', nhan: 'Loại phòng', kieu: 'select', nguon: 'loaiPhong', batBuoc: true },
        { key: 'ghiChu', nhan: 'Ghi chú', kieu: 'textarea', dai: 300 }]
    },
    'dich-vu': {
      tieuDe: 'Dịch vụ', xem: NHAN_VIEN, them: ['QuanTri'], sua: ['QuanTri'], xoa: ['QuanTri'],
      cot: [
        { key: 'ma', nhan: 'Mã', sapXep: 'ma' },
        { key: 'ten', nhan: 'Tên', sapXep: 'ten' },
        { key: 'nhomDichVu', nhan: 'Nhóm', luaChon: NHOM_DICH_VU },
        { key: 'donGia', nhan: 'Đơn giá (đ)', sapXep: 'donGia', kieu: 'tien' },
        { key: 'thueSuat', nhan: 'Thuế (%)' },
        { key: 'dangHoatDong', nhan: 'Đang bán', kieu: 'coKhong' }],
      loc: [{ key: 'nhomDichVu', nhan: 'Nhóm', kieu: 'select', luaChon: NHOM_DICH_VU }],
      truong: [
        { key: 'ma', nhan: 'Mã', batBuoc: true, dai: 30, mau: /^[A-Za-z0-9_-]+$/, loiMau: 'Chỉ gồm chữ không dấu, số, _ và -.' },
        { key: 'ten', nhan: 'Tên', batBuoc: true, dai: 150 },
        { key: 'nhomDichVu', nhan: 'Nhóm', kieu: 'select', luaChon: NHOM_DICH_VU, batBuoc: true },
        { key: 'donGia', nhan: 'Đơn giá (đ)', kieu: 'number', batBuoc: true, min: 0, max: 1000000000 },
        { key: 'thueSuat', nhan: 'Thuế suất (%)', kieu: 'number', batBuoc: true, min: 0, max: 100, buoc: 'any', macDinh: 10 },
        { key: 'dangHoatDong', nhan: 'Đang bán', kieu: 'checkbox', macDinh: true }]
    },
    'khach-hang': {
      tieuDe: 'Khách hàng', xem: TAT_CA, them: ['QuanTri', 'LeTan'], sua: ['QuanTri', 'LeTan', 'KhachHang'],
      xoa: ['QuanTri', 'LeTan'],
      cot: [
        { key: 'hoTen', nhan: 'Họ tên', sapXep: 'hoTen' },
        { key: 'soDienThoai', nhan: 'Điện thoại', sapXep: 'soDienThoai' },
        { key: 'email', nhan: 'Email' },
        { key: 'soGiayTo', nhan: 'Số giấy tờ' },
        { key: 'quocTich', nhan: 'Quốc tịch' }],
      loc: [
        { key: 'soDienThoai', nhan: 'Điện thoại', kieu: 'text' },
        { key: 'soGiayTo', nhan: 'Số giấy tờ', kieu: 'text' }],
      truong: [
        { key: 'hoTen', nhan: 'Họ tên', batBuoc: true, dai: 150 },
        { key: 'soDienThoai', nhan: 'Điện thoại', dai: 20, mau: SO_DIEN_THOAI, loiMau: 'Chỉ gồm chữ số, dấu + và khoảng trắng.' },
        { key: 'email', nhan: 'Email', kieu: 'email', dai: 256 },
        { key: 'loaiGiayTo', nhan: 'Loại giấy tờ', dai: 20 },
        { key: 'soGiayTo', nhan: 'Số giấy tờ', dai: 30 },
        { key: 'quocTich', nhan: 'Quốc tịch', dai: 60 },
        { key: 'diaChi', nhan: 'Địa chỉ', kieu: 'textarea', dai: 300 }]
    }
  });
})();
