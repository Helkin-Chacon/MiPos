using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiPos.Api.Responses;
using MiPos.Application.Identity.Interfaces;
using MiPos.Application.Identity.Requests;
using MiPos.Application.Identity.Responses;
using MiPos.Domain.Constants.Identity;

namespace MiPos.Api.Controllers;

[ApiController]
[Authorize(Policy = PermissionCodes.UsersAndRolesManage)]
[Route("api/v1/users")]
public class UsersController(IUserService users) : ControllerBase
{
    [HttpGet]
    [EndpointName("GetUsers")]
    public async Task<ActionResult<ApiResponse<List<UserResponse>>>> GetUsers(CancellationToken cancellationToken)
    {
        var result = await users.GetUsersAsync(cancellationToken);
        return Ok(new ApiResponse<List<UserResponse>> { Data = result });
    }

    [HttpGet("{userId:guid}")]
    [EndpointName("GetUserById")]
    public async Task<ActionResult<ApiResponse<UserResponse>>> GetUserById(Guid userId, CancellationToken cancellationToken)
    {
        var user = await users.GetUserByIdAsync(userId, cancellationToken);
        return Ok(new ApiResponse<UserResponse> { Data = user });
    }

    [HttpPost]
    [EndpointName("CreateUser")]
    public async Task<ActionResult<ApiResponse<UserResponse>>> CreateUser(CreateUserRequest request, CancellationToken cancellationToken)
    {
        var user = await users.CreateUserAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, new ApiResponse<UserResponse> { Data = user });
    }

    [HttpPut("{userId:guid}")]
    [EndpointName("UpdateUser")]
    public async Task<ActionResult<ApiResponse<bool>>> UpdateUser(Guid userId, UpdateUserRequest request, CancellationToken cancellationToken)
    {
        await users.UpdateUserAsync(userId, request, cancellationToken);
        return Ok(new ApiResponse<bool> { Data = true });
    }

    [HttpPatch("{userId:guid}/status")]
    [EndpointName("UpdateUserStatus")]
    public async Task<ActionResult<ApiResponse<bool>>> UpdateUserStatus(Guid userId, UpdateUserStatusRequest request, CancellationToken cancellationToken)
    {
        await users.UpdateUserStatusAsync(userId, request.IsActive!.Value, cancellationToken);
        return Ok(new ApiResponse<bool> { Data = true });
    }
}
