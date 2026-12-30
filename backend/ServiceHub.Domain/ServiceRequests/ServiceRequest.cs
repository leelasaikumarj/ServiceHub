using ServiceHub.Domain.Catalogue;
using ServiceHub.Domain.Profiles;
using ServiceHub.Domain.Quotations;

namespace ServiceHub.Domain.ServiceRequests;

/// <summary>Stores an independently owned customer request and its selected location snapshot.</summary>
public sealed class ServiceRequest
{
    private ServiceRequest() { }

    /// <summary>Gets the request's public identifier.</summary>
    public Guid Id { get; private set; }

    /// <summary>Gets the customer profile that owns this request.</summary>
    public Guid CustomerProfileId { get; private set; }

    /// <summary>Gets the owner profile navigation.</summary>
    public CustomerProfile CustomerProfile { get; private set; } = null!;

    /// <summary>Gets the selected catalogue service.</summary>
    public Guid ServiceId { get; private set; }

    /// <summary>Gets the selected service navigation.</summary>
    public Service Service { get; private set; } = null!;

    /// <summary>Gets the customer's description of the problem or requirement.</summary>
    public string Description { get; private set; } = "";

    /// <summary>Gets the customer's request classification.</summary>
    public ServiceRequestType RequestType { get; private set; }

    /// <summary>Gets whether the customer asks for a professional inspection.</summary>
    public bool RequiresInspection { get; private set; }

    /// <summary>Gets the address selected for this request, preserved as a snapshot.</summary>
    public string AddressLine { get; private set; } = "";

    /// <summary>Gets the city of the selected address, when supplied.</summary>
    public string? City { get; private set; }

    /// <summary>Gets the customer-supplied general locality shared with professionals.</summary>
    public string? Locality { get; private set; }

    /// <summary>Gets the state of the selected address, when supplied.</summary>
    public string? State { get; private set; }

    /// <summary>Gets the Indian PIN code of the selected address, when supplied.</summary>
    public string? PostalCode { get; private set; }

    /// <summary>Gets an optional landmark for the selected address.</summary>
    public string? Landmark { get; private set; }

    /// <summary>Gets the selected latitude in decimal degrees.</summary>
    public decimal Latitude { get; private set; }

    /// <summary>Gets the selected longitude in decimal degrees.</summary>
    public decimal Longitude { get; private set; }

    /// <summary>Gets the request's lifecycle status.</summary>
    public ServiceRequestStatus Status { get; private set; }

    /// <summary>Gets the time the request was created.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Gets the time the request was last changed.</summary>
    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Gets the durable time after which an unresponded open request is eligible to close.</summary>
    public DateTimeOffset ExpiresAt { get; private set; }

    /// <summary>Gets the time the request was closed, if it has closed.</summary>
    public DateTimeOffset? ClosedAt { get; private set; }

    /// <summary>Gets the time the customer cancelled the request, if cancelled.</summary>
    public DateTimeOffset? CancelledAt { get; private set; }

    /// <summary>Gets the SQL Server concurrency token used to protect lifecycle transitions.</summary>
    public byte[] RowVersion { get; private set; } = [];
    public ICollection<Quotation> Quotations { get; private set; } = new List<Quotation>();
    public ICollection<InspectionAssignment> InspectionAssignments { get; private set; } = new List<InspectionAssignment>();

    /// <summary>Creates an open request with a seven-day expiry and an immutable location snapshot.</summary>
    /// <param name="id">The generated request identifier.</param>
    /// <param name="customerProfileId">The server-resolved customer profile identifier.</param>
    /// <param name="serviceId">The selected active service identifier.</param>
    /// <param name="description">The customer's requirement description.</param>
    /// <param name="requestType">The customer's request classification.</param>
    /// <param name="requiresInspection">Whether the customer requests an inspection.</param>
    /// <param name="addressLine">The selected address snapshot.</param>
    /// <param name="city">The city of the selected address.</param>
    /// <param name="state">The optional state of the selected address.</param>
    /// <param name="postalCode">The optional six-digit Indian PIN code.</param>
    /// <param name="landmark">An optional landmark.</param>
    /// <param name="latitude">The selected latitude in decimal degrees.</param>
    /// <param name="longitude">The selected longitude in decimal degrees.</param>
    /// <param name="now">The current UTC time.</param>
    /// <param name="locality">The optional general locality shared with professionals.</param>
    /// <returns>A new open service request.</returns>
    /// <exception cref="ArgumentException">A required identifier or value is invalid.</exception>
    public static ServiceRequest Create(
        Guid id,
        Guid customerProfileId,
        Guid serviceId,
        string description,
        ServiceRequestType requestType,
        bool requiresInspection,
        string addressLine,
        string city,
        string? state,
        string? postalCode,
        string? landmark,
        decimal latitude,
        decimal longitude,
        DateTimeOffset now,
        string? locality = null)
    {
        if (id == Guid.Empty || customerProfileId == Guid.Empty || serviceId == Guid.Empty)
            throw new ArgumentException("Request and owner identifiers must be valid.");
        if (string.IsNullOrWhiteSpace(description) || description.Length > 3000)
            throw new ArgumentException("A request description is required and must be at most 3000 characters.");
        if (!Enum.IsDefined(requestType))
            throw new ArgumentException("The request type is not supported.", nameof(requestType));
        if (string.IsNullOrWhiteSpace(addressLine) || addressLine.Length > 500)
            throw new ArgumentException("A service address is required and must be at most 500 characters.");
        if (string.IsNullOrWhiteSpace(city) || city.Length > 100)
            throw new ArgumentException("A city is required and must be at most 100 characters.");
        if (state?.Length > 100 || landmark?.Length > 250 || locality?.Length > 100)
            throw new ArgumentException("The state, locality or landmark is too long.");
        if (!string.IsNullOrWhiteSpace(postalCode) &&
            (postalCode.Length != 6 || postalCode.Any(character => character is < '0' or > '9')))
            throw new ArgumentException("The PIN code must contain six digits.");
        if (latitude is < -90 or > 90 || longitude is < -180 or > 180)
            throw new ArgumentException("The selected coordinates are outside the valid range.");

        return new ServiceRequest
        {
            Id = id,
            CustomerProfileId = customerProfileId,
            ServiceId = serviceId,
            Description = description.Trim(),
            RequestType = requestType,
            RequiresInspection = requiresInspection,
            AddressLine = addressLine.Trim(),
            City = city.Trim(),
            Locality = string.IsNullOrWhiteSpace(locality) ? null : locality.Trim(),
            State = string.IsNullOrWhiteSpace(state) ? null : state.Trim(),
            PostalCode = string.IsNullOrWhiteSpace(postalCode) ? null : postalCode,
            Landmark = string.IsNullOrWhiteSpace(landmark) ? null : landmark.Trim(),
            Latitude = latitude,
            Longitude = longitude,
            Status = ServiceRequestStatus.Open,
            CreatedAt = now,
            UpdatedAt = now,
            ExpiresAt = now.AddDays(7)
        };
    }

    /// <summary>Cancels an open request while preserving its record.</summary>
    /// <param name="now">The current UTC time.</param>
    /// <returns><see langword="true"/> when the request transitioned to Cancelled.</returns>
    public bool TryCancel(DateTimeOffset now)
    {
        if (Status != ServiceRequestStatus.Open || ExpiresAt <= now)
            return false;

        Status = ServiceRequestStatus.Cancelled;
        CancelledAt = now;
        UpdatedAt = now;
        return true;
    }

    /// <summary>Closes an open request whose durable expiry time has elapsed.</summary>
    /// <param name="now">The current UTC time.</param>
    /// <returns><see langword="true"/> when the request transitioned to Closed.</returns>
    public bool TryCloseExpired(DateTimeOffset now)
    {
        if (Status != ServiceRequestStatus.Open || ExpiresAt > now)
            return false;

        Status = ServiceRequestStatus.Closed;
        ClosedAt = now;
        UpdatedAt = now;
        return true;
    }
}
