using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using FormeSoap.Data;
using FormeSoap.Extensions;
using FormeSoap.Models.ViewModels;

namespace FormeSoap.Controllers
{
    public class CartController : Controller
    {
        private readonly FormeSoapDbContext _context;
        private const string CartSessionKey = "Cart";

        public CartController(FormeSoapDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            var cart = HttpContext.Session.Get<List<CartItem>>(CartSessionKey) ?? new List<CartItem>();
            return View(cart);
        }

        [HttpPost]
        public IActionResult Add(int productId, int quantity = 1)
        {
            var product = _context.Products.Find(productId);
            if (product == null)
            {
                return NotFound();
            }

            var cart = HttpContext.Session.Get<List<CartItem>>(CartSessionKey) ?? new List<CartItem>();
            var cartItem = cart.FirstOrDefault(c => c.ProductId == productId);

            if (cartItem != null)
            {
                cartItem.Quantity += quantity;
                if (!product.IsPreOrder && cartItem.Quantity > product.StockQuantity)
                {
                    cartItem.Quantity = product.StockQuantity;
                }
            }
            else
            {
                int finalQuantity = quantity;
                if (!product.IsPreOrder && finalQuantity > product.StockQuantity)
                {
                    finalQuantity = product.StockQuantity;
                }
                
                cart.Add(new CartItem
                {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    ImageUrl = product.ImageUrl,
                    Price = product.Price,
                    Quantity = finalQuantity,
                    StockQuantity = product.StockQuantity,
                    IsPreOrder = product.IsPreOrder
                });
            }

            HttpContext.Session.Set(CartSessionKey, cart);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public IActionResult Remove(int productId)
        {
            var cart = HttpContext.Session.Get<List<CartItem>>(CartSessionKey);
            if (cart != null)
            {
                var item = cart.FirstOrDefault(c => c.ProductId == productId);
                if (item != null)
                {
                    cart.Remove(item);
                    HttpContext.Session.Set(CartSessionKey, cart);
                }
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public IActionResult UpdateQuantity(int productId, int quantity)
        {
            var cart = HttpContext.Session.Get<List<CartItem>>(CartSessionKey);
            if (cart != null)
            {
                var item = cart.FirstOrDefault(c => c.ProductId == productId);
                if (item != null)
                {
                    if (quantity < 1) quantity = 1;
                    if (!item.IsPreOrder && quantity > item.StockQuantity)
                    {
                        quantity = item.StockQuantity;
                    }
                    item.Quantity = quantity;
                    HttpContext.Session.Set(CartSessionKey, cart);
                }
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
