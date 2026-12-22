
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using OrdersService.Models;

namespace OrdersService.Controllers;

[ApiController]
[Route("api/orders")]
public class OrdersController(IHttpClientFactory httpClientFactory) : ControllerBase
{
    private static readonly List<Order> Orders = [];
    private static readonly Dictionary<int, List<CreateOrderItem>> Carts = new();

    private readonly HttpClient _gateway = httpClientFactory.CreateClient("Gateway");

    [HttpGet]
    public IActionResult GetAll()
    {
        return Ok(Orders);
    }

    [HttpGet("{id:int}")]
    public IActionResult GetById(int id)
    {
        var order = Orders.FirstOrDefault(o => o.Id == id);

        if (order is null)
            return NotFound();

        return Ok(order);
    }

    [HttpGet("cart/{userId:int}")]
    public IActionResult GetCart(int userId)
    {
        if (!Carts.ContainsKey(userId))
            Carts[userId] = new List<CreateOrderItem>();

        return Ok(Carts[userId]);
    }

    [HttpPost("cart/{userId:int}/items")]
    public IActionResult AddToCart(int userId, CreateOrderItem item)
    {
        if (item.Quantity <= 0)
            return BadRequest(new { message = "Количество товара должно быть больше нуля" });

        if (!Carts.ContainsKey(userId))
            Carts[userId] = new List<CreateOrderItem>();

        var cartItem = Carts[userId].FirstOrDefault(i => i.ProductId == item.ProductId);

        if (cartItem is not null)
        {
            Carts[userId].Remove(cartItem);
            Carts[userId].Add(new CreateOrderItem(
                item.ProductId,
                cartItem.Quantity + item.Quantity));
        }
        else
        {
            Carts[userId].Add(item);
        }

        return Ok(Carts[userId]);
    }

    [HttpDelete("cart/{userId:int}/items/{productId:int}")]
    public IActionResult RemoveFromCart(int userId, int productId)
    {
        if (!Carts.ContainsKey(userId))
            return NotFound();

        var item = Carts[userId].FirstOrDefault(i => i.ProductId == productId);

        if (item is null)
            return NotFound();

        Carts[userId].Remove(item);

        return Ok(Carts[userId]);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateOrderRequest request)
    {
        if (request.Items.Count == 0 || request.Items.Any(i => i.Quantity <= 0))
            return BadRequest(new { message = "Некорректный состав заказа" });

        var userResponse = await _gateway.GetAsync($"/api/users/{request.UserId}");

        if (userResponse.StatusCode == HttpStatusCode.NotFound)
            return BadRequest(new { message = "Пользователь не найден" });

        if (!userResponse.IsSuccessStatusCode)
            return StatusCode(502, new { message = "Ошибка проверки пользователя через Gateway" });

        var order = new Order
        {
            Id = Orders.Count == 0 ? 1 : Orders.Max(o => o.Id) + 1,
            UserId = request.UserId
        };

        foreach (var item in request.Items)
        {
            var productResponse = await _gateway.GetAsync($"/api/products/{item.ProductId}");

            if (productResponse.StatusCode == HttpStatusCode.NotFound)
                return BadRequest(new { message = $"Товар {item.ProductId} не найден" });

            if (!productResponse.IsSuccessStatusCode)
                return StatusCode(502, new { message = "Ошибка получения товара через Gateway" });

            var product = await productResponse.Content.ReadFromJsonAsync<ProductResponse>();

            if (product is null || product.Stock < item.Quantity)
                return BadRequest(new { message = $"Недостаточно товара {item.ProductId} на складе" });

            order.Items.Add(new OrderItem
            {
                ProductId = product.Id,
                Quantity = item.Quantity,
                UnitPrice = product.Price
            });

            order.TotalPrice += product.Price * item.Quantity;
        }

        Orders.Add(order);

        return CreatedAtAction(nameof(GetById), new { id = order.Id }, order);
    }

    private record ProductResponse(
        int Id,
        string Name,
        string Description,
        decimal Price,
        int Stock);
}
