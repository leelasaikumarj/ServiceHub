using ServiceHub.Domain.Profiles;

namespace ServiceHub.Domain.ServiceRequests;

public sealed class InspectionAssignment
{
    private InspectionAssignment() { }

    public Guid Id { get; private set; }
    public Guid ServiceRequestId { get; private set; }
    public ServiceRequest ServiceRequest { get; private set; } = null!;
    public Guid ProfessionalProfileId { get; private set; }
    public ProfessionalProfile ProfessionalProfile { get; private set; } = null!;
    public InspectionAssignmentStatus Status { get; private set; }
    public DateTimeOffset AssignedAt { get; private set; }
    public DateTimeOffset? ReleasedAt { get; private set; }
    public InspectionRecord? InspectionRecord { get; private set; }

    public static InspectionAssignment Create(
        Guid id,
        Guid serviceRequestId,
        Guid professionalProfileId,
        DateTimeOffset now)
    {
        if (id == Guid.Empty || serviceRequestId == Guid.Empty || professionalProfileId == Guid.Empty)
            throw new ArgumentException("Inspection assignment and ownership identifiers must be valid.");

        return new InspectionAssignment
        {
            Id = id,
            ServiceRequestId = serviceRequestId,
            ProfessionalProfileId = professionalProfileId,
            Status = InspectionAssignmentStatus.Assigned,
            AssignedAt = now
        };
    }

    public bool Release(DateTimeOffset now)
    {
        if (Status != InspectionAssignmentStatus.Assigned)
            return false;

        Status = InspectionAssignmentStatus.Released;
        ReleasedAt = now;
        return true;
    }
}
