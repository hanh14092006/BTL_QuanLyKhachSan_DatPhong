using API.HealthChecks;
using API.Middleware;
using BLL;
using DAL;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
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
builder.Services.AddSwaggerGen();

builder.Services.AddProblemDetails(o => o.CustomizeProblemDetails = ctx =>
    ctx.ProblemDetails.Extensions["traceId"] = ctx.HttpContext.TraceIdentifier);
builder.Services.AddExceptionHandler<XuLyLoi>();

var chuoiKetNoi = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Thiếu chuỗi kết nối DefaultConnection");
builder.Services.AddSingleton(new KetNoiCsdl(chuoiKetNoi));
builder.Services.AddScoped<ILoaiPhongRepository, LoaiPhongRepository>();
builder.Services.AddScoped<LoaiPhongService>();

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

app.UseAuthorization();
app.MapControllers();

// live: tiến trình còn sống; ready: dùng được (kết nối được CSDL)
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = c => c.Tags.Contains("ready") });

app.Run();

// Cho phép project IntegrationTests truy cập Program
public partial class Program { }
