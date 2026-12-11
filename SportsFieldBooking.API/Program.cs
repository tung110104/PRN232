using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.OData;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OData.ModelBuilder;
using Microsoft.OpenApi.Models;
using SportsFieldBooking.API.Services;
using SportsFieldBooking.Business.Services;
using SportsFieldBooking.DataAccess;
using SportsFieldBooking.DataAccess.Entities;
using SportsFieldBooking.DataAccess.Repositories;

var builder = WebApplication.CreateBuilder(args);

// 1. Database & Repository + Unit of Work
builder.Services.AddDbContext<SportsFieldBookingDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

// 2. Business Services (tai su dung 100% tu SportsFieldBooking.Business)
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IFieldService, FieldService>();
builder.Services.AddScoped<IPricingService, PricingService>();
builder.Services.AddScoped<IBookingService, BookingService>();
builder.Services.AddScoped<IPaymentService, PaymentService>();
builder.Services.AddScoped<IPromotionService, PromotionService>();
builder.Services.AddScoped<IReviewService, ReviewService>();
builder.Services.AddScoped<IReportService, ReportService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IWalletService, WalletService>();
builder.Services.AddScoped<IPointService, PointService>();
builder.Services.AddScoped<IMaintenanceService, MaintenanceService>();
builder.Services.AddScoped<IRefundService, RefundService>();
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();
builder.Services.AddHostedService<ExpiredBookingCleanupService>();

// 3. OData EDM Model (Chapter 04)
var odataBuilder = new ODataConventionModelBuilder();
odataBuilder.EntityType<FieldPricingRule>().HasKey(e => e.PricingRuleId);
odataBuilder.EntityType<FieldImage>().HasKey(e => e.ImageId);
odataBuilder.EntitySet<Field>("Fields");
odataBuilder.EntitySet<Booking>("Bookings");
odataBuilder.EntitySet<FieldPricingRule>("FieldPricingRules");
odataBuilder.EntitySet<GoldenDay>("GoldenDays");
odataBuilder.EntitySet<Promotion>("Promotions");
odataBuilder.EntitySet<WalletTransaction>("WalletTransactions");
odataBuilder.EntitySet<PointTransaction>("PointTransactions");
odataBuilder.EntitySet<MaintenanceRequest>("MaintenanceRequests");
odataBuilder.EntitySet<User>("Users");

// 4. Controllers + Content Negotiation (JSON & XML - Chapter 03) + OData (Chapter 04)
builder.Services.AddControllers(options =>
{
    options.RespectBrowserAcceptHeader = true;
    options.ReturnHttpNotAcceptable = true;
})
.AddJsonOptions(options =>
{
    options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
})
.AddXmlSerializerFormatters()
.AddOData(opt => opt
    .Select()
    .Filter()
    .OrderBy()
    .Expand()
    .Count()
    .SetMaxTop(100)
    .AddRouteComponents("odata", odataBuilder.GetEdmModel()));

// 5. JWT Bearer Authentication (Chapter 06)
var jwtSection = builder.Configuration.GetSection("Jwt");
var jwtKey = Encoding.UTF8.GetBytes(jwtSection["Key"]!);

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSection["Issuer"],
            ValidAudience = jwtSection["Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(jwtKey)
        };
    });

builder.Services.AddAuthorization();

// 6. CORS cho JavaScript / Frontend Client (Chapter 07)
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowClient", policy =>
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod());
});

// 7. Swagger / OpenAPI kem JWT Authorize (Chapter 01 & 06)
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "SportsFieldBooking API (PRN232)",
        Version = "v1",
        Description = "RESTful Web API + OData + JWT Bearer cho hệ thống đặt sân thể thao"
    });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Nhập JWT token (chỉ dán token, không cần gõ 'Bearer ')"
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseHttpsRedirection();
}

app.UseCors("AllowClient");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
