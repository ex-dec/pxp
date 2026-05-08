using Microsoft.AspNetCore.Http;

namespace ProxmoxProvisioner.API.Common.Exceptions;

public class ForbiddenAppException : AppException
{
    public ForbiddenAppException(string message = "Forbidden")
        : base("ERR-002-FORBIDDEN", message, StatusCodes.Status403Forbidden) { }
}
