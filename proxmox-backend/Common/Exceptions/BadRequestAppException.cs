using Microsoft.AspNetCore.Http;

namespace ProxmoxProvisioner.API.Common.Exceptions;

public class BadRequestAppException : AppException
{
    public BadRequestAppException(string message)
        : base("ERR-004-BADREQUEST", message, StatusCodes.Status400BadRequest) { }
}
