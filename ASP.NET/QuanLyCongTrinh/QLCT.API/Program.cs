using Microsoft.EntityFrameworkCore;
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
builder.Services.AddDbContext<ProjectQlcongTrinhLtcsdlContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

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
