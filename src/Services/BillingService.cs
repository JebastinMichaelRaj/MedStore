using Microsoft.EntityFrameworkCore;
namespace MedStore;

public interface IBillingService
{
    Task<int> CreateAsync(string customer, string user, IEnumerable<LineInput> lines);
}

public class BillingService(AppDb db, IConfiguration cfg, ILogger<BillingService> log) : IBillingService
{
    public async Task<int> CreateAsync(string customer, string user, IEnumerable<LineInput> input)
    {
        var lines = input.Where(l => l.MedicineId != null && l.Quantity > 0)
            .GroupBy(l => l.MedicineId.Value)
            .Select(g => (Id: g.Key, Qty: g.Sum(x => x.Quantity.Value))).OrderBy(x => x.Id).ToList();
        if (lines.Count == 0) throw new InvalidOperationException("Add at least one medicine with a quantity.");

        // Disposing without Commit rolls back every stock change.
        await using var tx = await db.Database.BeginTransactionAsync();
        var inv = new Invoice { Customer = customer?.Trim(), CreatedBy = user };
        var today = DateTime.Today;
        foreach (var (id, qty) in lines)
        {
            // Conditional update prevents two cashiers from overselling.
            var changed = await db.Medicines.Where(m => m.Id == id && m.Quantity >= qty && m.ExpiryDate >= today)
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.Quantity, m => m.Quantity - qty));
            var med = await db.Medicines.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id);
            if (changed == 0) throw new InvalidOperationException($"{med?.Name ?? "Medicine"}: not enough stock, or expired.");
            inv.Lines.Add(new InvoiceLine { MedicineId = id, Name = med.Name, Quantity = qty, UnitPrice = med.UnitPrice, LineTotal = qty * med.UnitPrice });
        }
        inv.Subtotal = inv.Lines.Sum(l => l.LineTotal);
        inv.Tax = Math.Round(inv.Subtotal * cfg.GetValue("Billing:TaxPercent", 12m) / 100, 2, MidpointRounding.AwayFromZero);
        inv.Total = inv.Subtotal + inv.Tax;
        db.Invoices.Add(inv);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        log.LogInformation("Invoice {Id} created by {User}", inv.Id, user);
        return inv.Id;
    }
}
