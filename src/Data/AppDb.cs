using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
namespace MedStore;

public class AppDb(DbContextOptions<AppDb> o) : IdentityDbContext<IdentityUser>(o)
{
    public DbSet<Medicine> Medicines => Set<Medicine>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<Invoice> Invoices => Set<Invoice>();

    protected override void ConfigureConventions(ModelConfigurationBuilder c) => c.Properties<decimal>().HavePrecision(18, 2);
    protected override void OnModelCreating(ModelBuilder m)
    {
        base.OnModelCreating(m);
        m.Entity<InvoiceLine>().HasOne(l => l.Medicine).WithMany().OnDelete(DeleteBehavior.Restrict);
    }
    public override Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        foreach (var e in ChangeTracker.Entries().Where(e => e.Entity is Medicine or Supplier && e.State is EntityState.Added or EntityState.Modified))
            foreach (var p in e.Properties)
                if (p.CurrentValue is string s) p.CurrentValue = s.Trim();
        return base.SaveChangesAsync(ct);
    }
}

public static class Seed
{
    public static async Task RunAsync(IServiceProvider sp, IConfiguration cfg)
    {
        using var scope = sp.CreateScope();
        var s = scope.ServiceProvider;
        var db = s.GetRequiredService<AppDb>();
        await db.Database.EnsureCreatedAsync();
        var roles = s.GetRequiredService<RoleManager<IdentityRole>>();
        var users = s.GetRequiredService<UserManager<IdentityUser>>();
        foreach (var role in new[] { "Admin", "Pharmacist", "Cashier" })
        {
            if (!await roles.RoleExistsAsync(role)) await roles.CreateAsync(new IdentityRole(role));
            var email = $"{role.ToLower()}@medstore.local";
            if (await users.FindByEmailAsync(email) != null) continue;
            var u = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
            var r = await users.CreateAsync(u, cfg["Seed:Password"]);
            if (!r.Succeeded) throw new InvalidOperationException(string.Join("; ", r.Errors.Select(x => x.Description)));
            await users.AddToRoleAsync(u, role);
        }
        if (await db.Medicines.AnyAsync()) return;
        var sup = new Supplier { Name = "Sample Pharma Distributors", Contact = "A. Kumar", Address = "12 Market Road", Email = "sales@example.com", Phone = "9000000000" };
        Medicine M(string n, string g, string c, int q, decimal p, int days) => new()
        { Name = n, GenericName = g, Category = c, BatchNumber = "B-" + n[..3].ToUpper(), Manufacturer = "Sample Labs", Quantity = q, UnitPrice = p, ReorderLevel = 20, ExpiryDate = DateTime.Today.AddDays(days), Supplier = sup };
        db.Medicines.AddRange(M("Paracetamol 500", "Paracetamol", "Analgesic", 200, 2, 400),
            M("Amoxicillin 250", "Amoxicillin", "Antibiotic", 15, 6, 200),
            M("Cetirizine 10", "Cetirizine", "Antihistamine", 80, 3, 45),
            M("ORS Sachet", "Oral rehydration salts", "Electrolyte", 50, 20, -10));
        await db.SaveChangesAsync();
    }
}
