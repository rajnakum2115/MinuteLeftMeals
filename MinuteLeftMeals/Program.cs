using MinuteLeftMeals.Services.Repositories;
using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MinuteLeftMeals.Data;
using MinuteLeftMeals.Models;
using MinuteLeftMeals.Services;

var builder = WebApplication.CreateBuilder(args);

// Database
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// Identity with custom ApplicationUser
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

// MVC + Razor Pages
builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();

// Session for buyer cart
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.Cookie.Name = ".MinuteLeftMeals.Session";
    options.IdleTimeout = TimeSpan.FromHours(6);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/buyer/account/login";
    options.AccessDeniedPath = "/buyer/account/login";
    options.Events.OnRedirectToLogin = context =>
    {
        var returnUrl = (context.Request.Path + context.Request.QueryString).ToString();
        var loginPath = context.Request.Path.StartsWithSegments("/seller", StringComparison.OrdinalIgnoreCase)
            ? "/seller/account/login"
            : "/buyer/account/login";
        var redirectUri = string.IsNullOrEmpty(returnUrl)
            ? loginPath
            : $"{loginPath}?returnUrl={Uri.EscapeDataString(returnUrl)}";
        context.Response.Redirect(redirectUri);
        return Task.CompletedTask;
    };

    options.Events.OnRedirectToAccessDenied = context =>
    {
        var returnUrl = (context.Request.Path + context.Request.QueryString).ToString();
        var loginPath = context.Request.Path.StartsWithSegments("/seller", StringComparison.OrdinalIgnoreCase)
            ? "/seller/account/login"
            : "/buyer/account/login";
        var redirectUri = string.IsNullOrEmpty(returnUrl)
            ? loginPath
            : $"{loginPath}?returnUrl={Uri.EscapeDataString(returnUrl)}";
        context.Response.Redirect(redirectUri);
        return Task.CompletedTask;
    };
});

// Custom services
builder.Services.AddScoped<IGeoFilterService, GeoFilterService>();
builder.Services.AddScoped<IDiscountService, DiscountService>();
builder.Services.AddScoped<IAnalyticsService, AnalyticsService>();
builder.Services.AddScoped<IReservationRepository, ReservationRepository>();
builder.Services.AddScoped<ISellerRepository, SellerRepository>();
builder.Services.AddScoped<IBatchRepository, BatchRepository>();
builder.Services.AddScoped<IItemRepository, ItemRepository>();
builder.Services.AddScoped<IReviewRepository, ReviewRepository>();
builder.Services.AddScoped<IBuyerRepository, BuyerRepository>();
builder.Services.AddHostedService<MinuteLeftMeals.Services.ExpireReservationsService>();

var app = builder.Build();

// Middleware
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Ensure database is created and migrations are applied
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    dbContext.Database.Migrate();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

// Default route
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "buyer_account",
    pattern: "buyer/{controller=BuyerPortal}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "seller_account",
    pattern: "seller/{controller=SellerPortal}/{action=Index}/{id?}");

app.MapRazorPages();

// Seed Identity roles & admin
await IdentitySeeder.SeedAsync(app.Services);

app.Run();
