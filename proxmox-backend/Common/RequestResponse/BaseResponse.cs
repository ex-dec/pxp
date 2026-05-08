namespace ProxmoxProvisioner.API.Common.RequestResponse;

public class BaseResponse<TData, TInfo>
{
    public bool Success { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public TData? Data { get; set; }
    public TInfo? Info { get; set; }
    public object? Error { get; set; }
}
