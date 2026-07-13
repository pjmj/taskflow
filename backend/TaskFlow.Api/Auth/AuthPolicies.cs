using TaskFlow.Domain;

namespace TaskFlow.Api.Auth;

/// <summary>
/// Central definition of the authorization policies. Roles are hierarchical in intent
/// (Admin &gt; Manager &gt; Member &gt; Viewer); each policy lists the roles that satisfy it so the
/// mapping is explicit and auditable in one place. This is the single source of truth referenced
/// by the requirements doc.
/// </summary>
public static class AuthPolicies
{
    /// <summary>Any authenticated user can read (Viewer and above).</summary>
    public const string ReadAccess = "ReadAccess";

    /// <summary>Create/update/move tasks and add comments (Member and above).</summary>
    public const string WriteTasks = "WriteTasks";

    /// <summary>Create/update/delete projects (Manager and above).</summary>
    public const string ManageProjects = "ManageProjects";

    /// <summary>View the analytics dashboard (Manager and above).</summary>
    public const string ViewAnalytics = "ViewAnalytics";

    /// <summary>Administrative actions such as user management (Admin only).</summary>
    public const string AdminOnly = "AdminOnly";

    public static readonly IReadOnlyDictionary<string, string[]> RolesFor =
        new Dictionary<string, string[]>
        {
            [ReadAccess]     = new[] { nameof(UserRole.Viewer), nameof(UserRole.Member), nameof(UserRole.Manager), nameof(UserRole.Admin) },
            [WriteTasks]     = new[] { nameof(UserRole.Member), nameof(UserRole.Manager), nameof(UserRole.Admin) },
            [ManageProjects] = new[] { nameof(UserRole.Manager), nameof(UserRole.Admin) },
            [ViewAnalytics]  = new[] { nameof(UserRole.Manager), nameof(UserRole.Admin) },
            [AdminOnly]      = new[] { nameof(UserRole.Admin) },
        };
}
