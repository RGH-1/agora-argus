namespace Argus.Web.Data.Entities;

/// <summary>An Operator may see this client app (AA-69). Admins see every client and need no rows.</summary>
public class OperatorClientApp
{
    /// <summary>The Operator's Identity user id (AspNetUsers.Id).</summary>
    public string UserId { get; set; } = string.Empty;
    public int ClientAppId { get; set; }
    public ClientApp ClientApp { get; set; } = null!;
}