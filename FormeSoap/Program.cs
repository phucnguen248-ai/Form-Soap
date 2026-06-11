using FormeSoap.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.Cookies;
using FormeSoap.Services;
using PayOS;

var builder = WebApplication.CreateBuilder(args);

var payOsConfig = builder.Configuration.GetSection("PayOS");
PayOSClient payOSClient = new PayOSClient(payOsConfig["ClientId"] ?? "", payOsConfig["ApiKey"] ?? "", payOsConfig["ChecksumKey"] ?? "");
builder.Services.AddSingleton(payOSClient);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});
builder.Services.AddDbContext<FormeSoapDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddTransient<IEmailSender, EmailSender>();
builder.Services.AddMemoryCache();
builder.Services.AddScoped<IImageManager, ImageManagerService>();
builder.Services.AddHostedService<PaymentTimeoutService>();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
    });

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var imageManager = scope.ServiceProvider.GetRequiredService<IImageManager>();
    
    var seedImages = new Dictionary<string, (string Name, string Url)>
    {
        { "HOME_HERO_BANNER_1", ("Home Hero Banner 1", "/images/Banner.png") },
        { "HOME_HERO_BANNER_2", ("Home Hero Banner 2", "/images/Banner2.png") },
        { "HOME_HERO_BANNER_3", ("Home Hero Banner 3", "/images/Banner3.png") },
        { "HOME_WHO_WE_ARE_1", ("Home Who We Are 1", "/images/whoweare.png") },
        { "HOME_WHO_WE_ARE_2", ("Home Who We Are 2", "/images/whoweare.png") },
        { "HOME_WHO_WE_ARE_3", ("Home Who We Are 3", "/images/whoweare.png") },
        { "HOME_WHO_WE_ARE_4", ("Home Who We Are 4", "/images/whoweare.png") },
        { "HOME_BRAND_STORY", ("Home Brand Story", "/images/brand_story.png") },
        { "ABOUT_STORY_IMAGE", ("About Story Image", "https://images.unsplash.com/photo-1549646452-f4da41215b2e?q=80&w=800&auto=format&fit=crop") },
        { "PRODUCTS_HERO_BANNER", ("Products Hero Banner", "https://images.unsplash.com/photo-1549488344-c6a6f6f96614?q=80&w=1200&auto=format&fit=crop") },
        { "BLOG_HERO_BANNER", ("Blog Hero Banner", "https://images.unsplash.com/photo-1600857062241-98e5dba7f214?q=80&w=1200&auto=format&fit=crop") },
        { "FALLBACK_PRODUCT_IMAGE", ("Fallback Product Image", "/images/new_product.png") },
        { "FALLBACK_WORKSHOP_IMAGE", ("Fallback Workshop Image", "https://images.unsplash.com/photo-1608248543803-ba4f8c70ae0b?q=80&w=400&auto=format&fit=crop") },
        { "FALLBACK_BLOG_IMAGE", ("Fallback Blog Image", "https://images.unsplash.com/photo-1600857062241-98e5dba7f214?q=80&w=600&auto=format&fit=crop") },
        { "FALLBACK_GENERAL_IMAGE", ("Fallback General Image", "/images/Banner.png") }
    };

    foreach (var kvp in seedImages)
    {
        await imageManager.CreateIfNotExistsAsync(kvp.Key, kvp.Value.Name, kvp.Value.Url);
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseSession();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
