using Microsoft.AspNetCore.Http;

namespace ProxmoxProvisioner.API.Common.Exceptions;

public class UnauthorizedAppException : AppException
{
    public UnauthorizedAppException(string message = "Unauthorized")
        : base("ERR-001-UNAUTHORIZED", message, StatusCodes.Status401Unauthorized) { }
}
