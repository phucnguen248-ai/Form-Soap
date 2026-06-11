using Microsoft.AspNetCore.Mvc;
using System;
using System.Threading.Tasks;
using FormeSoap.Data;
using PayOS;
using PayOS.Models.Webhooks;

namespace FormeSoap.Controllers
{
    [ApiController]
    [Route("api/webhook")]
    public class WebhookController : ControllerBase
    {
        private readonly PayOSClient _payOSClient;
        private readonly FormeSoapDbContext _context;

        public WebhookController(PayOSClient payOSClient, FormeSoapDbContext context)
        {
            _payOSClient = payOSClient;
            _context = context;
        }

        [HttpPost("payos")]
        public async Task<IActionResult> PayOSWebhook([FromBody] Webhook body)
        {
            try
            {
                WebhookData data = await _payOSClient.Webhooks.VerifyAsync(body);
                
                if (data == null)
                    return BadRequest();

                if (data.Code == "00")
                {
                    var orderCodeStr = data.OrderCode.ToString();
                    // orderCode = yyMMddHHmm (10 chars) + orderId
                    if (orderCodeStr.Length > 10)
                    {
                        var orderIdStr = orderCodeStr.Substring(10);
                        if (int.TryParse(orderIdStr, out int orderId))
                        {
                            var order = await _context.Orders.FindAsync(orderId);
                            if (order != null && order.PaymentMethod == "PayOS")
                            {
                                order.IsPaid = true;
                                order.Status = "Paid";
                                await _context.SaveChangesAsync();
                            }
                        }
                    }
                }
                
                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }
    }
}
