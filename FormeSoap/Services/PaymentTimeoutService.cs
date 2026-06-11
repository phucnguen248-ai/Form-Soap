using Microsoft.Extensions.Hosting;
using System.Threading;
using System.Threading.Tasks;
using System;
using Microsoft.Extensions.DependencyInjection;
using FormeSoap.Data;
using Microsoft.EntityFrameworkCore;
using System.Linq;

namespace FormeSoap.Services
{
    public class PaymentTimeoutService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;

        public PaymentTimeoutService(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using (var scope = _serviceProvider.CreateScope())
                    {
                        var context = scope.ServiceProvider.GetRequiredService<FormeSoapDbContext>();
                        
                        var expiredOrders = await context.Orders
                            .Include(o => o.OrderItems)
                            .ThenInclude(oi => oi.Product)
                            .Where(o => o.Status == "Pending" && o.PaymentMethod == "PayOS" && o.PaymentExpiredAt != null && o.PaymentExpiredAt <= DateTime.UtcNow)
                            .ToListAsync(stoppingToken);

                        foreach (var order in expiredOrders)
                        {
                            order.Status = "Expired";
                            
                            // Restore inventory
                            foreach (var item in order.OrderItems)
                            {
                                if (item.Product != null)
                                {
                                    item.Product.StockQuantity += item.Quantity;
                                }
                            }
                        }

                        if (expiredOrders.Any())
                        {
                            await context.SaveChangesAsync(stoppingToken);
                        }
                    }
                }
                catch (Exception)
                {
                    // Log error if logger exists, else ignore
                }

                await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
            }
        }
    }
}
