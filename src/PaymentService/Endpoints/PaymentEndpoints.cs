using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using PaymentService.Domain.Entities;
using PaymentService.Domain.Enums;
using PaymentService.Infrastructure.Data;
using PaymentService.Models.Requests;
using PaymentService.Models.Responses;
using System.Security.Claims;

namespace PaymentService.Endpoints;

// PAY-001: POST /api/payment/initiate — initiate a payment record
public class InitiatePaymentEndpoint(PaymentDbContext db) : Endpoint<InitiatePaymentRequest>
{
    public override void Configure()
    {
        Post("/api/payment/initiate");
        Description(d => d.WithTags("Payment"));
    }

    public override async Task HandleAsync(InitiatePaymentRequest req, CancellationToken ct)
    {
        var userId = User.FindFirst("sub")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId)) { await SendUnauthorizedAsync(ct); return; }

        var record = new PaymentRecord
        {
            TransactionId = Guid.NewGuid().ToString("N"),
            UserId        = userId,
            OrderId       = req.OrderId,
            Amount        = req.Amount,
            Currency      = req.Currency,
            Status        = PaymentStatus.Pending,
            CreatedAt     = DateTime.UtcNow,
            UpdatedAt     = DateTime.UtcNow
        };

        db.Payments.Add(record);
        await db.SaveChangesAsync(ct);

        await SendCreatedAtAsync<GetPaymentStatusEndpoint>(
            new { transactionId = record.TransactionId },
            PaymentMapper.MapResponse(record),
            cancellation: ct);
    }
}

// PAY-002: POST /api/payment/callback — provider webhook
public class PaymentCallbackEndpoint(PaymentDbContext db) : Endpoint<PaymentCallbackRequest>
{
    public override void Configure()
    {
        Post("/api/payment/callback");
        AllowAnonymous(); // secured by signature verification (TODO: add HMAC header check)
        Description(d => d.WithTags("Payment"));
    }

    public override async Task HandleAsync(PaymentCallbackRequest req, CancellationToken ct)
    {
        var record = await db.Payments.FirstOrDefaultAsync(p => p.TransactionId == req.TransactionId, ct);
        if (record is null) { await SendNotFoundAsync(ct); return; }

        record.Status            = req.Status;
        record.ProviderReference = req.ProviderReference;
        record.FailureReason     = req.FailureReason;
        record.UpdatedAt         = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);
        await SendNoContentAsync(ct);
    }
}

// PAY-003: GET /api/payment/{transactionId} — get payment status (owner)
public class GetPaymentStatusEndpoint(PaymentDbContext db) : EndpointWithoutRequest
{
    public override void Configure()
    {
        Get("/api/payment/{transactionId}");
        Description(d => d.WithTags("Payment"));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var userId        = User.FindFirst("sub")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var transactionId = Route<string>("transactionId");

        var record = await db.Payments.FirstOrDefaultAsync(
            p => p.TransactionId == transactionId && p.UserId == userId, ct);

        if (record is null) { await SendNotFoundAsync(ct); return; }
        await SendOkAsync(PaymentMapper.MapResponse(record), ct);
    }
}

// PAY-004: GET /api/payment/admin — get all payments (admin)
public class GetAllPaymentsAdminEndpoint(PaymentDbContext db) : EndpointWithoutRequest
{
    public override void Configure()
    {
        Get("/api/payment/admin");
        Roles("Administrators");
        Description(d => d.WithTags("Payment:Admin"));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        int page     = Query<int>("page", isRequired: false) is > 0 and var p ? p : 1;
        int pageSize = Query<int>("pageSize", isRequired: false) is > 0 and var ps ? ps : 20;

        var query = db.Payments.OrderByDescending(p => p.CreatedAt);
        var total = await query.CountAsync(ct);
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);

        await SendOkAsync(new PagedPaymentsResponse(items.Select(PaymentMapper.MapResponse).ToList(), total, page, pageSize), ct);
    }
}

// PAY-005: POST /api/payment/admin/{id}/refund — refund payment (admin)
public class RefundPaymentAdminEndpoint(PaymentDbContext db) : Endpoint<RefundPaymentRequest>
{
    public override void Configure()
    {
        Post("/api/payment/admin/{id}/refund");
        Roles("Administrators");
        Description(d => d.WithTags("Payment:Admin"));
    }

    public override async Task HandleAsync(RefundPaymentRequest req, CancellationToken ct)
    {
        var id     = Route<int>("id");
        var record = await db.Payments.FindAsync([id], ct);
        if (record is null) { await SendNotFoundAsync(ct); return; }

        if (record.Status != PaymentStatus.Completed)
        {
            AddError("Only completed payments can be refunded.");
            await SendErrorsAsync(409, ct);
            return;
        }

        record.Status    = PaymentStatus.Refunded;
        record.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);

        await SendOkAsync(PaymentMapper.MapResponse(record), ct);
    }
}

// ── Shared mapper ─────────────────────────────────────────────────────────────
file static class PaymentMapper
{
    public static PaymentResponse MapResponse(PaymentRecord r) =>
        new(r.Id, r.TransactionId, r.UserId, r.OrderId, r.Amount, r.Currency,
            r.Status, r.Status.ToString(), r.ProviderReference, r.FailureReason,
            r.CreatedAt, r.UpdatedAt);
}
