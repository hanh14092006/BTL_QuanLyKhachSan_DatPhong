using System.Text;
using API.HealthChecks;
using API.Middleware;
using BLL;
using DAL;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// 1. Log có cấu trúc
builder.Host.UseSerilog((context, cauHinh) => cauHinh
    .ReadFrom.Configuration(context.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console(outputTemplate:
        "[{Timestamp:HH:mm:ss} {Level:u3}] {MaTruyVet} {Message:lj}{NewLine}{Exception}"));

// 2. Đăng ký dịch vụ (DI)
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
// Nút "Authorize" trên Swagger để dán access token
builder.Services.AddSwaggerGen(o =>
{
    o.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });
    o.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        [new OpenApiSecurityScheme
        {
            Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
        }] = Array.Empty<string>()
    });
});

builder.Services.AddProblemDetails(o => o.CustomizeProblemDetails = ctx =>
    ctx.ProblemDetails.Extensions["traceId"] = ctx.HttpContext.TraceIdentifier);
builder.Services.AddExceptionHandler<XuLyLoi>();

var chuoiKetNoi = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Thiếu chuỗi kết nối DefaultConnection");
builder.Services.AddSingleton(new KetNoiCsdl(chuoiKetNoi));
builder.Services.AddScoped<ILoaiPhongRepository, LoaiPhongRepository>();
builder.Services.AddScoped<LoaiPhongService>();
builder.Services.AddScoped<IPhongRepository, PhongRepository>();
builder.Services.AddScoped<PhongService>();
builder.Services.AddScoped<IDichVuRepository, DichVuRepository>();
builder.Services.AddScoped<DichVuService>();
builder.Services.AddScoped<IKhachHangRepository, KhachHangRepository>();
builder.Services.AddScoped<KhachHangService>();
builder.Services.AddScoped<IBangGiaRepository, BangGiaRepository>();
builder.Services.AddScoped<BangGiaService>();
builder.Services.AddScoped<IDatPhongRepository, DatPhongRepository>();
builder.Services.AddScoped<DatPhongService>();
builder.Services.AddScoped<IThongBaoDatPhong, API.ThongBaoDatPhong>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<ILuuTruRepository, LuuTruRepository>();
builder.Services.AddScoped<LuuTruService>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<INguoiGoi, NguoiGoi>();
builder.Services.AddScoped<INhatKyRepository, NhatKyRepository>();
builder.Services.AddScoped<NhatKyService>();
builder.Services.AddScoped<INhatKy>(sp => sp.GetRequiredService<NhatKyService>());
builder.Services.AddScoped<INguoiDungRepository, NguoiDungRepository>();
builder.Services.AddScoped<XacThucService>();
builder.Services.AddScoped<IQuanLyNguoiDungRepository, QuanLyNguoiDungRepository>();
builder.Services.AddScoped<NguoiDungService>();
builder.Services.AddSingleton<IBamMatKhau, BamMatKhau>();
builder.Services.AddSingleton<ITaoToken, TaoToken>();
builder.Services.AddSingleton(builder.Configuration.GetSection("Smtp").Get<CauHinhSmtp>() ?? new CauHinhSmtp());
builder.Services.AddSingleton<IGuiEmail, GuiEmail>();

// Xác thực JWT. Khoá ký KHÔNG nằm trong mã nguồn (user-secrets hoặc biến môi trường)
var jwt = builder.Configuration.GetSection("Jwt").Get<CauHinhJwt>() ?? new CauHinhJwt();
if (Encoding.UTF8.GetByteCount(jwt.Key) < 32)
    throw new InvalidOperationException("Thiếu Jwt:Key (cần ít nhất 32 ký tự).");
builder.Services.AddSingleton(jwt);
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
{
    o.MapInboundClaims = false;   // giữ nguyên tên claim "sub", "role"
    o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidIssuer = jwt.Issuer,
        ValidAudience = jwt.Audience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
        ClockSkew = TimeSpan.FromSeconds(30),
        NameClaimType = "sub",
        RoleClaimType = "role"
    };
});

// Mặc định MỌI API đều phải đăng nhập; chỗ nào công khai phải ghi rõ [AllowAnonymous]
builder.Services.AddAuthorization(o =>
    o.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

builder.Services.AddHealthChecks()
    .AddCheck<KiemTraSqlServer>("sqlserver", tags: new[] { "ready" });

var app = builder.Build();

// 3. Đường đi của request (thứ tự quan trọng)
app.UseMiddleware<MaTruyVet>();
app.UseSerilogRequestLogging();
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Giao diện AngularJS trong wwwroot. Đặt trước xác thực để trang đăng nhập mở được.
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthentication();   // bạn là ai
app.UseAuthorization();    // bạn được làm gì
app.MapControllers();

// live: tiến trình còn sống; ready: dùng được (kết nối được CSDL)
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false }).AllowAnonymous();
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = c => c.Tags.Contains("ready") }).AllowAnonymous();

app.Run();

// Cho phép project IntegrationTests truy cập Program
public partial class Program { }
