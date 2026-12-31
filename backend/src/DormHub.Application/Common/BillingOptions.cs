namespace DormHub.Application.Common;

/// <summary>Billing settings read from configuration ("Billing" section).</summary>
public record BillingOptions(decimal LatePenaltyRate);
