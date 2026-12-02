using Microsoft.AspNetCore.Mvc;

namespace NexaFlow.API.Services.Workspaces;

internal static class WorkspaceOwnershipTransferHttpResults
{
    public static IActionResult PasswordFailure(
        WorkspaceOwnershipTransferPasswordStatus status)
    {
        return status switch
        {
            WorkspaceOwnershipTransferPasswordStatus.InvalidRequest =>
                new BadRequestObjectResult(new
                {
                    message = "Invalid request."
                }),

            _ => new ObjectResult(new
            {
                message = "Unable to verify your password."
            })
            {
                StatusCode = StatusCodes.Status403Forbidden
            }
        };
    }

    public static IActionResult Response(
        WorkspaceOwnershipTransferResponseResult result)
    {
        return result switch
        {
            WorkspaceOwnershipTransferResponseResult.Accepted or
            WorkspaceOwnershipTransferResponseResult.Declined =>
                new NoContentResult(),

            WorkspaceOwnershipTransferResponseResult.InvalidRequest =>
                new BadRequestObjectResult(new
                {
                    message = "Invalid request."
                }),

            WorkspaceOwnershipTransferResponseResult.Conflict =>
                Conflict(),

            _ => Unavailable()
        };
    }

    public static IActionResult Conflict()
    {
        return new ConflictObjectResult(new
        {
            message = "The workspace ownership state has changed."
        });
    }

    public static IActionResult Unavailable()
    {
        return new NotFoundObjectResult(new
        {
            message = "Ownership transfer is unavailable."
        });
    }
}
