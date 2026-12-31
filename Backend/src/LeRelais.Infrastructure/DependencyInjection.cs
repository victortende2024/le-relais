using LeRelais.Infrastructure.Auth;
using LeRelais.Infrastructure.Inventory;
using LeRelais.Infrastructure.Invoices;
using LeRelais.Infrastructure.MultiTenancy;
using LeRelais.Infrastructure.Orders;
using LeRelais.Infrastructure.Payments;
using LeRelais.Infrastructure.Persistence;
using LeRelais.Infrastructure.Seeding;
using LeRelais.Infrastructure.Shipments;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Text;

namespace LeRelais.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<ITenantProvider, HttpContextTenantProvider>();

        services.AddDbContext<AppDbContext>(opt =>
            opt.UseSqlServer(configuration.GetConnectionString("Default")));

        services.Configure<JwtOptions>(configuration.GetSection("Jwt"));
        services.AddSingleton<IJwtTokenService, JwtTokenService>();
        services.AddSingleton<IPasswordHasher, BCryptPasswordHasher>();
        services.AddScoped<IInventoryService, InventoryService>();
        services.AddScoped<IOrderService, OrderService>();
        services.AddScoped<IInvoiceService, InvoiceService>();
        services.AddSingleton<IInvoicePdfRenderer, InvoicePdfRenderer>();
        services.AddSingleton<PaynowGatewayStub>();
        services.AddSingleton<IPaymentGateway>(sp => sp.GetRequiredService<PaynowGatewayStub>());
        services.AddScoped<IPaymentService, PaymentService>();
        services.AddScoped<ICarrierService, CarrierService>();
        services.AddScoped<IShipmentService, ShipmentService>();
      
        
        services.AddScoped<IDemoSeedService, DemoSeedService>();

        return services;
    }
}
