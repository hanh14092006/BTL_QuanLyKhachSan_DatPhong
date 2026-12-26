using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using BLL;
using Microsoft.IdentityModel.Tokens;
using Model;

namespace DAL;

public class CauHinhJwt
{
    public string Key { get; set; } = "";
    public string Issuer { get; set; } = "HotelSystem";
    public string Audience { get; set; } = "HotelSystem";
    public int AccessTokenPhut { get; set; } = 15;
    public int RefreshTokenNgay { get; set; } = 7;
}

public class TaoToken : ITaoToken
{
    private readonly CauHinhJwt _cauHinh;
    public TaoToken(CauHinhJwt cauHinh) => _cauHinh = cauHinh;

    // Access token: ghi sẵn "ai, vai trò gì, hết hạn khi nào" và ký bằng khoá bí mật
    public (string Token, DateTime HetHanUtc) TaoAccessToken(NguoiDung nguoiDung)
    {
        var hetHan = DateTime.UtcNow.AddMinutes(_cauHinh.AccessTokenPhut);
        var claims = new[]
        {
            new Claim("sub", nguoiDung.Id.ToString()),
            new Claim("email", nguoiDung.Email),
            new Claim("role", nguoiDung.VaiTro)
        };
        var khoa = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_cauHinh.Key));
        var token = new JwtSecurityToken(
            issuer: _cauHinh.Issuer,
            audience: _cauHinh.Audience,
            claims: claims,
            expires: hetHan,
            signingCredentials: new SigningCredentials(khoa, SecurityAlgorithms.HmacSha256));
        return (new JwtSecurityTokenHandler().WriteToken(token), hetHan);
    }

    public string BamMa(string ma) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(ma)));

    // Refresh token: chuỗi ngẫu nhiên. CSDL chỉ giữ bản băm, lộ CSDL cũng không dùng được.
    public (string Ma, string MaBam, DateTime HetHanUtc) TaoMaLamMoi()
    {
        var ma = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        return (ma, BamMa(ma), DateTime.UtcNow.AddDays(_cauHinh.RefreshTokenNgay));
    }
}
