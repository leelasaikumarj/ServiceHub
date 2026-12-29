namespace ServiceHub.Domain.ServiceRequests;

/// <summary>Represents the lifecycle state of a customer service request.</summary>
public enum ServiceRequestStatus
{
    /// <summary>The request is open for future professional responses.</summary>
    Open,

    /// <summary>The request has closed and remains available as history.</summary>
    Closed,

    /// <summary>The customer cancelled the request before it closed.</summary>
    Cancelled
}
