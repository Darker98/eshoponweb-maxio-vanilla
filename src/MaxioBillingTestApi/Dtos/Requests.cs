using System.Text.Json.Serialization;

namespace MaxioBillingTestApi.Dtos;

// One request DTO per exposed operation, shaped after the corresponding Maxio API operation's
// own wire format - envelope-wrapped, snake_case fields - per docs/maxio-billing-service-route-map.md
// and confirmed live against the suite's actual request bodies. [JsonPropertyName] is a
// per-property data-contract annotation, not a naming-policy/serializer-option change: the
// default camelCase policy is untouched.

public class EnsureCustomerRequest
{
    [JsonPropertyName("customer")]
    public CustomerFields Customer { get; set; } = new();
}

public class CustomerFields
{
    public string Reference { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;

    [JsonPropertyName("first_name")]
    public string FirstName { get; set; } = string.Empty;

    [JsonPropertyName("last_name")]
    public string LastName { get; set; } = string.Empty;
}

public class CreateSubscriptionRequest
{
    [JsonPropertyName("subscription")]
    public SubscriptionFields Subscription { get; set; } = new();
}

public class SubscriptionFields
{
    [JsonPropertyName("customer_reference")]
    public string? CustomerReference { get; set; }

    [JsonPropertyName("product_handle")]
    public string ProductHandle { get; set; } = string.Empty;
}

public class RecordUsageRequest
{
    [JsonPropertyName("usage")]
    public UsageFields Usage { get; set; } = new();
}

public class UsageFields
{
    public int Quantity { get; set; }
    public string? Memo { get; set; }
}

public class MigrationFields
{
    [JsonPropertyName("product_handle")]
    public string ProductHandle { get; set; } = string.Empty;
}

public class PreviewPlanChangeRequest
{
    [JsonPropertyName("migration")]
    public MigrationFields Migration { get; set; } = new();
}

public class CommitPlanChangeRequest
{
    [JsonPropertyName("migration")]
    public MigrationFields Migration { get; set; } = new();
}

public class CancelSubscriptionRequest
{
    [JsonPropertyName("subscription")]
    public CancelFields? Subscription { get; set; }
}

public class CancelFields
{
    [JsonPropertyName("cancellation_message")]
    public string? CancellationMessage { get; set; }

    [JsonPropertyName("reason_code")]
    public string? ReasonCode { get; set; }
}
