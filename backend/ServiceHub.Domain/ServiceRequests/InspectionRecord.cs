namespace ServiceHub.Domain.ServiceRequests;

public sealed class InspectionRecord
{
    private InspectionRecord() { }

    public Guid Id { get; private set; }
    public Guid InspectionAssignmentId { get; private set; }
    public InspectionAssignment InspectionAssignment { get; private set; } = null!;
    public string CompletedByUserId { get; private set; } = "";
    public DateTimeOffset CompletedAt { get; private set; }

    public static InspectionRecord Create(
        Guid id,
        Guid inspectionAssignmentId,
        string completedByUserId,
        DateTimeOffset completedAt)
    {
        if (id == Guid.Empty || inspectionAssignmentId == Guid.Empty)
            throw new ArgumentException("Inspection record identifiers must be valid.");
        if (string.IsNullOrWhiteSpace(completedByUserId))
            throw new ArgumentException("The completing Identity user is required.", nameof(completedByUserId));

        return new InspectionRecord
        {
            Id = id,
            InspectionAssignmentId = inspectionAssignmentId,
            CompletedByUserId = completedByUserId,
            CompletedAt = completedAt
        };
    }
}
