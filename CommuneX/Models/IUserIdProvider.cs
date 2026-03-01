using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;

public class CustomUserIdProvider : IUserIdProvider
{
    public string? GetUserId(HubConnectionContext connection)
    {
        // Lấy userId từ Claim NameIdentifier
        return connection.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    }
}
