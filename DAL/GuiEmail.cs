using System.Net.Mail;
using System.Text;
using BLL;

namespace DAL;

public class CauHinhSmtp
{
    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 1025;
    public string NguoiGui { get; set; } = "no-reply@hotel.local";
}

// Khi phát triển, thư đi vào Mailhog (không gửi ra ngoài thật)
public class GuiEmail : IGuiEmail
{
    private readonly CauHinhSmtp _cauHinh;
    public GuiEmail(CauHinhSmtp cauHinh) => _cauHinh = cauHinh;

    public async Task GuiAsync(string nguoiNhan, string tieuDe, string noiDung)
    {
        using var smtp = new SmtpClient(_cauHinh.Host, _cauHinh.Port);
        using var thu = new MailMessage(_cauHinh.NguoiGui, nguoiNhan, tieuDe, noiDung)
        {
            SubjectEncoding = Encoding.UTF8,
            BodyEncoding = Encoding.UTF8
        };
        await smtp.SendMailAsync(thu);
    }
}
