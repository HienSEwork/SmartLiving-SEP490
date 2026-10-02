namespace SmartLiving.BLL.Integrations.Push;

/// <summary>Mobile push channel of FE-19 (owner: PhucNV).</summary>
public interface IPushSender
{
    Task SendAsync(Guid userId, string title, string body, CancellationToken cancellationToken);
}

/// <summary>No push provider configured yet: in-app notifications are stored, push is skipped.</summary>
public sealed class NullPushSender : IPushSender
{
    public Task SendAsync(Guid userId, string title, string body, CancellationToken cancellationToken) => Task.CompletedTask;
}
