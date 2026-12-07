using MedStore;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var b = WebApplication.CreateBuilder(args);
b.Services.AddDbContext<AppDb>(o => o.UseSqlServer(b.Configuration.GetConnectionString("Default")));
b.Services.AddDefaultIdentity<IdentityUser>().AddRoles<IdentityRole>().AddEntityFrameworkStores<AppDb>();
b.Services.AddScoped<IBillingService, BillingService>();
b.Services.AddAuthorization(o => o.AddPolicy("Stock", p => p.RequireRole("Admin", "Pharmacist")));
b.Services.AddRazorPages(o =>
{
    o.Conventions.AuthorizeFolder("/");
    o.Conventions.AllowAnonymousToPage("/Error");
    o.Conventions.AuthorizePage("/Medicines/Edit", "Stock");
    o.Conventions.AuthorizeFolder("/Suppliers", "Stock");
    o.Conventions.AddAreaPageApplicationModelConvention("Identity", "/Account/Register",
        m => m.Filters.Add(new Microsoft.AspNetCore.Mvc.Authorization.AuthorizeFilter(
            new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder().RequireRole("Admin").Build())));
});

var app = b.Build();
app.UseExceptionHandler("/Error");
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapRazorPages();
await Seed.RunAsync(app.Services, app.Configuration);
app.Run();
