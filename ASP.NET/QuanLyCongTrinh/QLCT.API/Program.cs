using Microsoft.EntityFrameworkCore;
using Npgsql;
using QLCT.DAO.Entities;
using QLCT.DAO;
using QLCT.BUS;
using QLCT.API.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Dòng kết nối PostgreSQL
var defaultConn = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<ProjectQlcongTrinhLtcsdlContext>(options =>
    options.UseNpgsql(defaultConn));

// Cấu hình SMTP & đăng ký EmailService
builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("EmailSettings"));
builder.Services.AddScoped<EmailService>();
builder.Services.AddScoped<IEmailService>(sp => sp.GetRequiredService<EmailService>());

// Đăng ký các lớp DAO và BUS (Dependency Injection)
builder.Services.AddScoped<NhatKyHeThongDAO>();
builder.Services.AddScoped<NhatKyHeThongBUS>();
builder.Services.AddScoped<PhongBanDAO>();
builder.Services.AddScoped<PhongBanBUS>();
builder.Services.AddScoped<NguoiDungDAO>();
builder.Services.AddScoped<NguoiDungBUS>();
builder.Services.AddScoped<NhanSuDAO>();
builder.Services.AddScoped<NhanSuBUS>();
builder.Services.AddScoped<CongTrinhDAO>();
builder.Services.AddScoped<CongTrinhBUS>();
builder.Services.AddScoped<PhanCongDAO>();
builder.Services.AddScoped<PhanCongBUS>();
builder.Services.AddScoped<NhatKyDAO>();
builder.Services.AddScoped<NhatKyBUS>();
builder.Services.AddScoped<VatTuDAO>();
builder.Services.AddScoped<VatTuBUS>();

var app = builder.Build();

// Cảnh báo ngay trên Console nếu chưa thay mật khẩu PostgreSQL mẫu
if (string.IsNullOrWhiteSpace(defaultConn) ||
    defaultConn.Contains("YOUR_POSTGRES_PASSWORD", StringComparison.OrdinalIgnoreCase))
{
    app.Logger.LogWarning(
        "CẢNH BÁO CẤU HÌNH DB: ConnectionStrings:DefaultConnection đang dùng mật khẩu mẫu 'YOUR_POSTGRES_PASSWORD'. " +
        "Hãy copy file 'QLCT.API/appsettings.Development.json.example' thành 'appsettings.Development.json' và điền mật khẩu PostgreSQL thật của máy bạn.");
}

// Bắt lỗi kết nối/xác thực PostgreSQL trả JSON tiếng Việt rõ ràng thay vì lỗi 500 khó hiểu
app.Use(async (context, next) =>
{
    try
    {
        await next();
    }
    catch (Exception ex) when (ex is PostgresException || ex is NpgsqlException || ex.InnerException is PostgresException || ex.InnerException is NpgsqlException)
    {
        var pgEx = ex as PostgresException ?? ex.InnerException as PostgresException;
        string msg = pgEx?.SqlState switch
        {
            "28P01" => "Sai mật khẩu kết nối PostgreSQL! Vui lòng copy file QLCT.API/appsettings.Development.json.example thành appsettings.Development.json (hoặc sửa QLCT.API/appsettings.json) và điền mật khẩu PostgreSQL của máy bạn.",
            "3D000" => "Chưa tìm thấy cơ sở dữ liệu 'Project_QLCongTrinh_LTCSDL' trên PostgreSQL. Vui lòng tạo database và chạy script QLCongTrinh.sql.",
            _ => $"Không kết nối được tới máy chủ PostgreSQL ({pgEx?.MessageText ?? ex.Message}). Vui lòng kiểm tra dịch vụ PostgreSQL và chuỗi kết nối DefaultConnection."
        };

        app.Logger.LogError(ex, "Lỗi kết nối PostgreSQL: {Message}", msg);
        if (!context.Response.HasStarted)
        {
            context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            context.Response.ContentType = "application/json; charset=utf-8";
            await context.Response.WriteAsJsonAsync(new { message = msg });
        }
    }
});

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
