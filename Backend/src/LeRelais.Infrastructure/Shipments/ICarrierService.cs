using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LeRelais.Infrastructure.Shipments;

public record AddCarrierCommand(Guid SellerTenantId, string CarrierEmail, string? Notes);

public record CarrierResult(bool Success, Guid? RelationshipId, string? Error)
{
    public static CarrierResult Ok(Guid id) => new(true, id, null);
    public static CarrierResult Fail(string err) => new(false, null, err);
}

public interface ICarrierService
{
    Task<CarrierResult> AddRelationshipAsync(AddCarrierCommand cmd, CancellationToken ct = default);
    Task<CarrierResult> RemoveRelationshipAsync(Guid relationshipId, Guid sellerTenantId, CancellationToken ct = default);
}