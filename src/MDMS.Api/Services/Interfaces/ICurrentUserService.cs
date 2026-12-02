using MDMS.Api.Authorization;

namespace MDMS.Api.Services.Interfaces;

public interface ICurrentUserService
{
    CurrentUser GetRequired();
}