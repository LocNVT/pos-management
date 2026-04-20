namespace POSGoogleSheets;

public enum OrderStatus { Draft, Successful, Cancelled }

/// <summary>A single product line within an order.</summary>
public class OrderDetail
{
    public string  ProductCode { get; set; } = "";
    public string  Product     { get; set; } = "";
    public int     Quantity    { get; set; }
    public decimal Price       { get; set; }
    public decimal Total       => Quantity * Price;
    public string  Time        { get; set; } = "";
}

/// <summary>An order grouping one or more product lines.</summary>
public class Order
{
    public string      OrderCode { get; set; } = "";
    public DateTime    CreatedAt { get; set; } = DateTime.Now;
    public OrderStatus Status    { get; set; } = OrderStatus.Draft;
    public List<OrderDetail> Details { get; set; } = new();
    public decimal GrandTotal => Details.Sum(d => d.Total);
}

/// <summary>Tag stored on each DataGridView row for context-menu logic.</summary>
public class GridRowData
{
    public string OrderCode { get; set; } = "";

    /// <summary>
    /// Non-null while the row is still in Draft state.
    /// Cleared to null once the order is finalized (Successful / Cancelled).
    /// </summary>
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
    string  Status);   // "Successful" or "Cancelled"
