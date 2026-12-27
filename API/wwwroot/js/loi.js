// Đổi lỗi ProblemDetails của API thành một câu để hiện lên màn hình
angular.module('khachSan').constant('thongBaoLoi', function (loi) {
  if (loi.status === 429) return 'Bạn thao tác quá nhanh, hãy đợi một phút.';
  if (loi.status === 403) return 'Bạn không có quyền làm việc này.';
  var d = loi.data || {};
  if (d.errors) return Object.keys(d.errors).map(function (k) { return d.errors[k].join(' '); }).join(' ');
  return d.detail || 'Không kết nối được máy chủ. Vui lòng thử lại.';
});
