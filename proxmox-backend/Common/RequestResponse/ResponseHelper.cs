namespace ProxmoxProvisioner.API.Common.RequestResponse;

public static class ResponseHelper
{
    public static BaseResponse<T, object?> Success<T>(T data, string message)
    {
        return new BaseResponse<T, object?>
        {
            Success = true,
            Code = "200",
            Message = message,
            Data = data
        };
    }

    public static BaseResponse<T, TInfo?> Success<T, TInfo>(T data, string message, TInfo? info)
    {
        return new BaseResponse<T, TInfo?>
        {
            Success = true,
            Code = "200",
            Message = message,
            Data = data,
            Info = info
        };
    }

    public static BaseResponse<TData?, object?> Error<TData>(
        TData? data,
        string code,
        string message,
        object? error = null
    )
    {
        return new BaseResponse<TData?, object?>
        {
            Success = false,
            Code = code,
            Message = message,
            Data = data,
            Error = error
        };
    }
}
