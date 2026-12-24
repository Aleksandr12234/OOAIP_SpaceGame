using System.Security.Cryptography;
using System.Text;

namespace Battle.Api;

[ApiController]
[Route("admin")]
public sealed class AdminController(GamePersistence store, RoomService games, IConfiguration config) : ControllerBase
{
    private bool Authorized()
    {
        var key = config["Battle:AdminKey"];
        return !string.IsNullOrWhiteSpace(key) && CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(key), Encoding.UTF8.GetBytes(Request.Headers["X-Admin-Key"].ToString()));
    }

    [HttpPost("dump")]
    public IResult Dump() => Authorized() ? Results.Ok(store.Dump()) : Results.Unauthorized();

    [HttpPost("restore")]
    [RequestSizeLimit(1024 * 1024)]
    public IResult Restore(GameDump[] records)
    {
        if (!Authorized())
            return Results.Unauthorized();
        try
        {
            var restored = games.Restore(records);
            return Results.Ok(new { restored, skipped = records.Length - restored });
        }
        catch (InvalidDataException) { return Results.BadRequest("Invalid match dump."); }
        catch (InvalidOperationException) { return Results.Conflict(); }
    }
}
