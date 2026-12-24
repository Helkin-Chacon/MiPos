using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiPos.Api.Operations;
using MiPos.Api.Responses;
using MiPos.Application.CashRegisters.Interfaces;
using MiPos.Application.CashRegisters.Requests;
using MiPos.Application.CashRegisters.Responses;

namespace MiPos.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/cash-register-sessions")]
[OperationHeaders(BranchHeader.Required)]
public class CashRegisterSessionsController(ICashRegisterSessionService sessions, OperationContext operationContext) : ControllerBase
{
    [HttpGet("current")]
    [EndpointName("GetCurrentCashRegisterSession")]
    public async Task<ActionResult<ApiResponse<CashRegisterSessionResponse>>> GetCurrentCashRegisterSession(
        CancellationToken cancellationToken)
    {
        var session = await sessions.GetCurrentCashRegisterSessionAsync(operationContext.RequireBusinessId(),
            operationContext.RequireBranchId(), cancellationToken);
        return Ok(new ApiResponse<CashRegisterSessionResponse> { Data = session });
    }

    [HttpPost]
    [EndpointName("OpenCashRegisterSession")]
    public async Task<ActionResult<ApiResponse<CashRegisterSessionResponse>>> OpenCashRegisterSession(
        OpenCashRegisterSessionRequest request, CancellationToken cancellationToken)
    {
        var session = await sessions.OpenCashRegisterSessionAsync(operationContext.RequireBusinessId(),
            operationContext.RequireBranchId(), request, cancellationToken);
        return CreatedAtAction(nameof(GetCurrentCashRegisterSession), new ApiResponse<CashRegisterSessionResponse> { Data = session });
    }

    [HttpPost("{sessionId:guid}/close")]
    [EndpointName("CloseCashRegisterSession")]
    public async Task<ActionResult<ApiResponse<CashRegisterSessionResponse>>> CloseCashRegisterSession(
        Guid sessionId, CloseCashRegisterSessionRequest request, CancellationToken cancellationToken)
    {
        var session = await sessions.CloseCashRegisterSessionAsync(operationContext.RequireBusinessId(),
            operationContext.RequireBranchId(), sessionId, request, cancellationToken);
        return Ok(new ApiResponse<CashRegisterSessionResponse> { Data = session });
    }

    [HttpGet("{sessionId:guid}/movements")]
    [EndpointName("GetCashRegisterMovements")]
    public async Task<ActionResult<ApiResponse<List<CashRegisterMovementResponse>>>> GetCashRegisterMovements(
        Guid sessionId, CancellationToken cancellationToken)
    {
        var result = await sessions.GetCashRegisterMovementsAsync(operationContext.RequireBusinessId(),
            operationContext.RequireBranchId(), sessionId, cancellationToken);
        return Ok(new ApiResponse<List<CashRegisterMovementResponse>> { Data = result });
    }

    [HttpPost("{sessionId:guid}/movements")]
    [EndpointName("CreateCashRegisterMovement")]
    public async Task<ActionResult<ApiResponse<CashRegisterMovementResponse>>> CreateCashRegisterMovement(
        Guid sessionId, CreateCashRegisterMovementRequest request, CancellationToken cancellationToken)
    {
        var result = await sessions.CreateCashRegisterMovementAsync(operationContext.RequireBusinessId(),
            operationContext.RequireBranchId(), sessionId, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, new ApiResponse<CashRegisterMovementResponse> { Data = result });
    }
}
