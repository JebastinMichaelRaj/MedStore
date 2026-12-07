using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
namespace MedStore;

public class Medicine
{
    public int Id { get; set; }
    [Required, StringLength(100)] public string Name { get; set; }
    [Required, StringLength(100)] public string GenericName { get; set; }
    [Required, StringLength(50)] public string Category { get; set; }
    [Required, StringLength(40)] public string BatchNumber { get; set; }
    [Required, StringLength(100)] public string Manufacturer { get; set; }
    [Range(0, 1000000)] public int Quantity { get; set; }
    [Range(0.01, 1000000)] public decimal UnitPrice { get; set; }
    [Range(0, 100000)] public int ReorderLevel { get; set; }
    [DataType(DataType.Date)] public DateTime ExpiryDate { get; set; } = DateTime.Today.AddYears(1);
    public int? SupplierId { get; set; }
    [BindNever] public Supplier Supplier { get; set; }
}
public class Supplier
{
    public int Id { get; set; }
    [Required, StringLength(100)] public string Name { get; set; }
    [Required, StringLength(100)] public string Contact { get; set; }
    [Required, StringLength(200)] public string Address { get; set; }
    [Required, EmailAddress, StringLength(100)] public string Email { get; set; }
    [Required, Phone, StringLength(20)] public string Phone { get; set; }
}
public class Invoice
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public string Customer { get; set; }
    public string CreatedBy { get; set; }
    public decimal Subtotal { get; set; }
    public decimal Tax { get; set; }
    public decimal Total { get; set; }
    public List<InvoiceLine> Lines { get; set; } = new();
}
public class InvoiceLine
{
    public int Id { get; set; }
    public int InvoiceId { get; set; }
    public int MedicineId { get; set; }
    public Medicine Medicine { get; set; }
    public string Name { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal { get; set; }
}
public class LineInput
{
    public int? MedicineId { get; set; }
    [Range(1, 10000)] public int? Quantity { get; set; }
}
