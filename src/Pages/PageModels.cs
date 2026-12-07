using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
namespace MedStore.Pages;

public abstract class ListModel : PageModel
{
    [BindProperty(SupportsGet = true)] public string Q { get; set; }
    [BindProperty(SupportsGet = true)] public string Sort { get; set; }
    [BindProperty(SupportsGet = true)] public int P { get; set; } = 1;
    public int Pages { get; private set; }
    protected async Task<List<T>> Slice<T>(IQueryable<T> q)
    {
        Pages = Math.Max(1, (await q.CountAsync() + 9) / 10);
        P = Math.Clamp(P, 1, Pages);
        return await q.Skip((P - 1) * 10).Take(10).ToListAsync();
    }
}

public class MedicinesModel(AppDb db) : ListModel
{
    public List<Medicine> Items;
    public async Task OnGetAsync()
    {
        IQueryable<Medicine> q = db.Medicines;
        if (!string.IsNullOrWhiteSpace(Q))
            q = q.Where(m => m.Name.Contains(Q) || m.GenericName.Contains(Q) || m.Category.Contains(Q) || m.BatchNumber.Contains(Q) || m.Manufacturer.Contains(Q));
        q = Sort switch { "stock" => q.OrderBy(m => m.Quantity), "expiry" => q.OrderBy(m => m.ExpiryDate), "price" => q.OrderBy(m => m.UnitPrice), _ => q.OrderBy(m => m.Name) };
        Items = await Slice(q);
    }
}

public class MedicineEditModel(AppDb db) : PageModel
{
    [BindProperty] public Medicine M { get; set; }
    public SelectList Suppliers;
    async Task Load() => Suppliers = new SelectList(await db.Suppliers.OrderBy(s => s.Name).ToListAsync(), "Id", "Name");
    public async Task<IActionResult> OnGetAsync(int? id)
    {
        await Load();
        M = id == null ? new Medicine() : await db.Medicines.FindAsync(id);
        return M == null ? NotFound() : Page();
    }
    public async Task<IActionResult> OnPostAsync(int? id)
    {
        if (!ModelState.IsValid) { await Load(); return Page(); }
        M.Id = id ?? 0;
        db.Update(M);
        await db.SaveChangesAsync();
        TempData["Flash"] = "Medicine saved.";
        return RedirectToPage("Index");
    }
    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        if (!User.IsInRole("Admin")) return Forbid();
        var m = await db.Medicines.FindAsync(id);
        if (m == null) return NotFound();
        db.Remove(m);
        try { await db.SaveChangesAsync(); TempData["Flash"] = "Medicine deleted."; }
        catch (DbUpdateException) { TempData["Flash"] = "This medicine appears on invoices and cannot be deleted."; }
        return RedirectToPage("Index");
    }
}

public class SuppliersModel(AppDb db) : ListModel
{
    public List<Supplier> Items;
    public async Task OnGetAsync()
    {
        IQueryable<Supplier> q = db.Suppliers;
        if (!string.IsNullOrWhiteSpace(Q)) q = q.Where(s => s.Name.Contains(Q) || s.Contact.Contains(Q) || s.Email.Contains(Q));
        Items = await Slice(Sort == "contact" ? q.OrderBy(s => s.Contact) : q.OrderBy(s => s.Name));
    }
}

public class SupplierEditModel(AppDb db) : PageModel
{
    [BindProperty] public Supplier S { get; set; }
    public async Task<IActionResult> OnGetAsync(int? id)
    {
        S = id == null ? new Supplier() : await db.Suppliers.FindAsync(id);
        return S == null ? NotFound() : Page();
    }
    public async Task<IActionResult> OnPostAsync(int? id)
    {
        if (!ModelState.IsValid) return Page();
        S.Id = id ?? 0;
        db.Update(S);
        await db.SaveChangesAsync();
        TempData["Flash"] = "Supplier saved.";
        return RedirectToPage("Index");
    }
    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var s = await db.Suppliers.FindAsync(id);
        if (s == null) return NotFound();
        db.Remove(s);
        try { await db.SaveChangesAsync(); TempData["Flash"] = "Supplier deleted."; }
        catch (DbUpdateException) { TempData["Flash"] = "Unlink this supplier's medicines before deleting."; }
        return RedirectToPage("Index");
    }
}

public class InvoicesModel(AppDb db) : ListModel
{
    public List<Invoice> Items;
    public async Task OnGetAsync()
    {
        IQueryable<Invoice> q = db.Invoices;
        if (!string.IsNullOrWhiteSpace(Q)) q = q.Where(i => i.Customer.Contains(Q) || i.CreatedBy.Contains(Q));
        Items = await Slice(Sort == "total" ? q.OrderByDescending(i => i.Total) : q.OrderByDescending(i => i.CreatedAt));
    }
}

public class NewInvoiceModel(AppDb db, IBillingService billing) : PageModel
{
    [BindProperty] public string Customer { get; set; }
    [BindProperty] public List<LineInput> Lines { get; set; } = new();
    public List<SelectListItem> Options;
    async Task Load()
    {
        var meds = await db.Medicines.Where(m => m.Quantity > 0 && m.ExpiryDate >= DateTime.Today).OrderBy(m => m.Name).ToListAsync();
        Options = meds.Select(m => new SelectListItem($"{m.Name} ({m.BatchNumber}) @ {m.UnitPrice:0.00}, stock {m.Quantity}", m.Id.ToString())).ToList();
        while (Lines.Count < 8) Lines.Add(new LineInput());
    }
    public Task OnGetAsync() => Load();
    public async Task<IActionResult> OnPostAsync()
    {
        if (ModelState.IsValid)
            try { var id = await billing.CreateAsync(Customer, User.Identity.Name, Lines); return RedirectToPage("View", new { id }); }
            catch (InvalidOperationException ex) { ModelState.AddModelError("", ex.Message); }
        await Load();
        return Page();
    }
}

public class InvoiceViewModel(AppDb db) : PageModel
{
    public Invoice I;
    public async Task<IActionResult> OnGetAsync(int id)
    {
        I = await db.Invoices.Include(i => i.Lines).FirstOrDefaultAsync(i => i.Id == id);
        return I == null ? NotFound() : Page();
    }
}

public class AlertsModel(AppDb db, IConfiguration cfg) : ListModel
{
    [BindProperty(SupportsGet = true)] public int? Days { get; set; }
    public List<Medicine> Items;
    public int Expired, Expiring, Low;
    public async Task OnGetAsync()
    {
        Days = Math.Clamp(Days ?? cfg.GetValue("Alerts:ExpiryDays", 90), 1, 3650);
        var today = DateTime.Today;
        var limit = today.AddDays(Days.Value);
        Expired = await db.Medicines.CountAsync(m => m.ExpiryDate < today);
        Expiring = await db.Medicines.CountAsync(m => m.ExpiryDate >= today && m.ExpiryDate <= limit);
        Low = await db.Medicines.CountAsync(m => m.Quantity <= m.ReorderLevel);
        var q = db.Medicines.Where(m => m.ExpiryDate <= limit || m.Quantity <= m.ReorderLevel);
        if (!string.IsNullOrWhiteSpace(Q)) q = q.Where(m => m.Name.Contains(Q));
        Items = await Slice(Sort == "stock" ? q.OrderBy(m => m.Quantity) : q.OrderBy(m => m.ExpiryDate));
    }
}
