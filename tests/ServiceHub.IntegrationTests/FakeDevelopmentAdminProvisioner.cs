using ServiceHub.Infrastructure.Identity;

namespace ServiceHub.IntegrationTests;

internal sealed class FakeDevelopmentAdminProvisioner : IDevelopmentAdminProvisioner
{
    public int Calls { get; private set; }

    public Task ProvisionAsync(CancellationToken cancellationToken)
    {
        Calls++;
        return Task.CompletedTask;
    }
}
