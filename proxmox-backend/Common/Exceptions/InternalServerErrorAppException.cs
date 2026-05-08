using Microsoft.AspNetCore.Http;

namespace ProxmoxProvisioner.API.Common.Exceptions;

public class InternalServerErrorAppException : AppException
{
    public InternalServerErrorAppException(string message)
        : base("ERR-005-INTERNALSERVERERROR", message, StatusCodes.Status500InternalServerError) { }
}
