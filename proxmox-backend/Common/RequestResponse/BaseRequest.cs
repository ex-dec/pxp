namespace ProxmoxProvisioner.API.Common.RequestResponse;

public class BaseRequest<T>
{
    public T Data { get; set; } = default!;
    public RequestOptions? Options { get; set; }
}

public class RequestOptions
{
    public bool RollbackOnFailure { get; set; }
}
