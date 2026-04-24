namespace POSGoogleSheets;

public enum OrderStatus { Draft, Successful, Cancelled }

/// <summary>A single product line within an order.</summary>
public class OrderDetail
{
    public string  ProductCode { get; set; } = "";
    public string  Product     { get; set; } = "";
    public int     Quantity    { get; set; }
    public decimal Price       { get; set; }
    
    // Support for item-level discount percentage
    public decimal DiscountPercent { get; set; }
    public decimal DiscountAmount => (Quantity * Price) * (DiscountPercent / 100);
    public decimal Total => (Quantity * Price) - DiscountAmount;
    
    public string  Time        { get; set; } = "";
}

/// <summary>An order grouping one or more product lines.</summary>
public class Order
{
    public string      OrderCode { get; set; } = "";
    public DateTime    CreatedAt { get; set; } = DateTime.Now;
    public OrderStatus Status    { get; set; } = OrderStatus.Draft;
    public List<OrderDetail> Details { get; set; } = new();
    
    // Support for order-level discount percentage
    public decimal OrderDiscountPercent { get; set; }
    public decimal OrderDiscountAmount => Details.Sum(d => d.Total) * (OrderDiscountPercent / 100);
    public decimal GrandTotal => Details.Sum(d => d.Total) - OrderDiscountAmount;
}

/// <summary>Inventory / Product definition</summary>
public record Product(
    string  ProductCode,
    string  ProductName,
    string  Category,
    decimal UnitPrice,
    decimal UnitCost,
    int     CurrentStock,
    int     MinStock);

/// <summary>Purchase Order header</summary>
public class PurchaseOrder
{
    public string POCode { get; set; } = "";
    public string Vendor { get; set; } = "";
    public DateTime Date { get; set; } = DateTime.Now;
    public List<PurchaseItem> Items { get; set; } = new();
    public decimal Total => Items.Sum(i => i.TotalPrice);
}

public record PurchaseItem(
    string ProductCode,
    string ProductName,
    int Qty,
    decimal Cost,
    decimal TotalPrice);

/// <summary>Discount Rule definition</summary>
public enum DiscountScope { Item, Order }
public enum DiscountType  { Percent, Fixed }

public record DiscountRule(
    string Code,
    DiscountScope Scope,
    DiscountType Type,
    decimal Value,
    decimal MinOrderValue = 0);

/// <summary>Tag stored on each DataGridView row for context-menu logic.</summary>
public class GridRowData
{
    public string OrderCode { get; set; } = "";
    public OrderDetail? Detail { get; set; }
}

/// <summary>
/// A flattened record returned by LoadOrdersAsync, ready for grid display.
/// </summary>
public record LoadedOrderRow(
    string  OrderCode,
    string  CreatedAt,
    string  ProductCode,
    string  Product,
    int     Qty,
    decimal Price,
    decimal Total,
    string  Status);
   // "Successful" or "Cancelled"
