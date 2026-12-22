namespace OrdersService.Models;

public class Order
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public List<OrderItem> Items { get; set; } = [];
    public decimal TotalPrice { get; set; }
    public string Status { get; set; } = "Created";
}

public class OrderItem
{
    public int ProductId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}

public record CreateOrderRequest(int UserId, List<CreateOrderItem> Items);
public record CreateOrderItem(int ProductId, int Quantity);
