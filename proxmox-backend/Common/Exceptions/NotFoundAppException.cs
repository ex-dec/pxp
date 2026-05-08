using Microsoft.AspNetCore.Http;

namespace ProxmoxProvisioner.API.Common.Exceptions;

public class NotFoundAppException : AppException
{
    public NotFoundAppException(string message)
        : base("ERR-003-NOTFOUND", message, StatusCodes.Status404NotFound) { }
}
