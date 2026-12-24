namespace AIEngineeringPatterns.Core.Tools;

public static class ToolApproval
{
    public static async ValueTask<bool> RequestAsync(ToolApprovalRequest request, ToolApprover? approver, TimeProvider clock,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (approver is null || clock.GetUtcNow() >= request.Ticket.ExpiresAt)
        {
            return false;
        }

        var decision = await approver(request, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        return decision is { Approved: true } && decision.Ticket == request.Ticket && clock.GetUtcNow() < request.Ticket.ExpiresAt;
    }
}
