using System.ComponentModel.DataAnnotations;
using Argus.Web.Services;
using Argus.Web.Data.Entities;

namespace Argus.Web.Models.Operators;

/// <summary>The operators page: the staff list plus the "new operator" form.</summary>
public class OperatorsViewModel
{
    public IReadOnlyList<StaffAccount> Accounts { get; set; } = [];

    /// <summary>Every client app, for the checkboxes (AA-69).</summary>
    public IReadOnlyList<ClientApp> Clients { get; set; } = [];

    /// <summary>Each Operator's assigned client app ids, by user id.</summary>
    public IReadOnlyDictionary<string, IReadOnlyList<int>> Assignments { get; set; } = new Dictionary<string, IReadOnlyList<int>>();
    public NewOperatorViewModel NewOperator { get; set; } = new();
}

public class NewOperatorViewModel
{
    [Required, StringLength(50), RegularExpression(@"^[a-zA-Z0-9._-]+$", ErrorMessage = "Use letters, digits, '.', '_' or '-'.")]
    [Display(Name = "Username")]
    public string UserName { get; set; } = string.Empty;

    // Identity also checks its own rules (a digit, upper and lower case, a symbol).
    [Required, StringLength(100, MinimumLength = 8), DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;
}