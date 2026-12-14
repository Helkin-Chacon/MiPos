using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiPos.Api.Responses;
using MiPos.Application.Identity.Interfaces;
using MiPos.Application.Identity.Requests;
using MiPos.Application.Identity.Responses;

namespace MiPos.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/profile")]
public class ProfileController(IProfileService profile) : ControllerBase
{
    [HttpGet]
    [EndpointName("GetProfile")]
    public async Task<ActionResult<ApiResponse<UserProfileResponse>>> GetProfile(CancellationToken cancellationToken)
    {
        var result = await profile.GetCurrentUserAsync(cancellationToken);
        return Ok(new ApiResponse<UserProfileResponse> { Data = result });
    }

    [HttpPut]
    [EndpointName("UpdateProfile")]
    public async Task<ActionResult<ApiResponse<bool>>> UpdateProfile(UpdateProfileRequest request, CancellationToken cancellationToken)
    {
        await profile.UpdateProfileAsync(request, cancellationToken);
        return Ok(new ApiResponse<bool> { Data = true });
    }

    [HttpPut("password")]
    [EndpointName("ChangePassword")]
    public async Task<ActionResult<ApiResponse<bool>>> ChangePassword(ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        await profile.ChangePasswordAsync(request, cancellationToken);
        return Ok(new ApiResponse<bool> { Data = true });
    }
}
