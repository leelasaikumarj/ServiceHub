namespace ServiceHub.Domain.ServiceRequests;

/// <summary>Describes how much of the required service the customer can identify.</summary>
public enum ServiceRequestType
{
    /// <summary>The customer knows the problem and selected the corresponding service.</summary>
    KnownProblem,

    /// <summary>The customer needs a professional to inspect and diagnose the problem.</summary>
    NeedsInspection
}
