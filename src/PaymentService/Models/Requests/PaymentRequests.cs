using PaymentService.Domain.Enums;

namespace PaymentService.Models.Requests;

public record InitiatePaymentRequest(int OrderId, decimal Amount, string Currency = "USD");

public record PaymentCallbackRequest(
    string TransactionId,
    PaymentStatus Status,
    string? ProviderReference,
    string? FailureReason);

public record RefundPaymentRequest(string? Reason);
