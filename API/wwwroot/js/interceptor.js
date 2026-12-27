// Mọi request đi qua đây: gắn access token, và khi token hết hạn thì tự làm mới.
angular.module('khachSan').factory('tokenInterceptor',
  ['$q', '$injector', '$location', 'phien', function ($q, $injector, $location, phien) {
    // Refresh token chỉ dùng được MỘT lần. Nhiều request cùng nhận 401
    // phải chờ chung một lần làm mới, nếu không server coi là token bị đánh cắp.
    var dangLamMoi = null;

    function laApiXacThuc(url) {
      return url.indexOf('api/auth/') >= 0 && url.indexOf('api/auth/toi') < 0;
    }

    function lamMoi() {
      if (!dangLamMoi) {
        var $http = $injector.get('$http');   // lấy muộn để tránh phụ thuộc vòng
        dangLamMoi = $http.post('api/auth/lam-moi', { refreshToken: phien.doc().refreshToken })
          .then(function (res) { phien.luu(res.data); })
          .finally(function () { dangLamMoi = null; });
      }
      return dangLamMoi;
    }

    function veDangNhap(loi) {
      phien.xoa();
      $location.path('/dang-nhap');
      return $q.reject(loi);
    }

    return {
      request: function (config) {
        var p = phien.doc();
        if (p && config.url.indexOf('api/') === 0 && !laApiXacThuc(config.url)) {
          config.headers.Authorization = 'Bearer ' + p.accessToken;
          config.tokenDaDung = p.accessToken;
        }
        return config;
      },

      responseError: function (loi) {
        var config = loi.config || {};
        if (loi.status !== 401 || !config.url || laApiXacThuc(config.url)) return $q.reject(loi);

        var p = phien.doc();
        if (!p || config.daThuLai) return veDangNhap(loi);
        config.daThuLai = true;   // chỉ thử lại một lần

        var $http = $injector.get('$http');
        // Token đã được làm mới (bởi request khác hoặc tab khác): chỉ cần gửi lại
        if (config.tokenDaDung !== p.accessToken) return $http(config);

        return lamMoi().then(
          function () { return $http(config); },
          function (loiLamMoi) {
            // Chỉ đăng xuất khi server từ chối token, không phải khi mất mạng
            return loiLamMoi.status === 401 ? veDangNhap(loi) : $q.reject(loiLamMoi);
          });
      }
    };
  }]);
