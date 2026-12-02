using LocalRag.Application;
using LocalRag.Domain;
using Microsoft.AspNetCore.Antiforgery;

namespace LocalRag.Api;

public static class WorkEndpoints
{
    public static void MapWorkEndpoints(this RouteGroupBuilder api)
    {
        api.MapPost("/work/configuration/read", (WorkConfigurationRequest request, WorkConfigurationService configuration, CancellationToken ct) =>
            ExecuteAsync(async () => Results.Ok(await configuration.ReadAsync(request.ProjectRoot, ct))));
        api.MapPost("/work/configuration/validate", (WorkConfigurationRequest request) =>
            ExecuteAsync(() => Task.FromResult<IResult>(Results.Ok(WorkConfiguration.Parse(request.Content ?? throw new ArgumentException("Work configuration content is required."))))));
        api.MapPost("/work/configuration/save", async (WorkConfigurationRequest request, WorkConfigurationService configuration, HttpContext context, IAntiforgery antiforgery, CancellationToken ct) =>
        {
            if (!ManagerEndpoints.SameOrigin(context.Request)) return Results.StatusCode(403);
            try { await antiforgery.ValidateRequestAsync(context); }
            catch (AntiforgeryValidationException) { return Results.StatusCode(403); }
            return await ExecuteAsync(async () => Results.Ok(await configuration.SaveAsync(request, ct)));
        }).RequireAuthorization(policy => policy.AddAuthenticationSchemes(ManagerEndpoints.CookieScheme).RequireAuthenticatedUser());
        api.MapPost("/work/overview", (WorkScopeRequest request, WorkService work, CancellationToken ct) =>
            ExecuteAsync(async () => Results.Ok(await work.GetOverviewAsync(request, ct))));
        api.MapPost("/work/items", (WorkItemsRequest request, WorkService work, CancellationToken ct) =>
            ExecuteAsync(async () => Results.Ok(await work.ListItemsAsync(request, ct))));
        api.MapPost("/work/item", (WorkItemRequest request, WorkService work, CancellationToken ct) =>
            ExecuteAsync(async () => await work.GetItemAsync(request, ct) is { } item ? Results.Ok(item) : Results.NotFound(new { error = "Work item is not available in the selected current project." })));
        api.MapPost("/work/check", async (WorkCheckRequest request, WorkService work, HttpContext context, IAntiforgery antiforgery, CancellationToken ct) =>
        {
            if (!ManagerEndpoints.SameOrigin(context.Request)) return Results.StatusCode(403);
            try { await antiforgery.ValidateRequestAsync(context); }
            catch (AntiforgeryValidationException) { return Results.StatusCode(403); }
            return await ExecuteAsync(async () => Results.Ok(await work.SetCheckedAsync(request, ct)));
        }).RequireAuthorization(policy => policy.AddAuthenticationSchemes(ManagerEndpoints.CookieScheme).RequireAuthenticatedUser());
    }

    private static async Task<IResult> ExecuteAsync(Func<Task<IResult>> action)
    {
        try { return await action(); }
        catch (ArgumentException error) { return Results.BadRequest(new { error = error.Message }); }
        catch (CatalogConflictException error) { return Results.Conflict(new { error = error.Message }); }
        catch (InvalidOperationException error) { return Results.Conflict(new { error = error.Message }); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        { return Results.Conflict(new { error = "Work source or configuration is unavailable, locked, or changed. Restore access and refresh before retrying." }); }
    }
}
