using PaymentService.Domain.Enums;

namespace PaymentService.Models.Responses;

public record PaymentResponse(
    int Id,
    string TransactionId,
    string UserId,
    int OrderId,
    decimal Amount,
    string Currency,
    PaymentStatus Status,
    string StatusLabel,
    string? ProviderReference,
    string? FailureReason,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public record PagedPaymentsResponse(
    IReadOnlyList<PaymentResponse> Items,
    int TotalCount,
    int Page,
    int PageSize);
