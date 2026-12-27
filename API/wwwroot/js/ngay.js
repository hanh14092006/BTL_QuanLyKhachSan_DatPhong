// API dùng chuỗi "yyyy-MM-dd", còn ô input type="date" của AngularJS cần đối tượng Date
angular.module('khachSan').constant('ngay', (function () {
  function hai(n) { return (n < 10 ? '0' : '') + n; }
  return {
    doc: function (chuoi) {
      if (!chuoi) return null;
      var p = chuoi.substring(0, 10).split('-');
      return new Date(+p[0], +p[1] - 1, +p[2]);
    },
    viet: function (d) { return d ? d.getFullYear() + '-' + hai(d.getMonth() + 1) + '-' + hai(d.getDate()) : null; },
    // Giờ người dùng nhập là giờ Việt Nam
    vietGio: function (d) { return this.viet(d) + 'T' + hai(d.getHours()) + ':' + hai(d.getMinutes()) + ':00+07:00'; },
    hienThi: function (chuoi) { return chuoi ? chuoi.substring(0, 10).split('-').reverse().join('/') : ''; }
  };
})());
