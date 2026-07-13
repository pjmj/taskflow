using TaskFlow.Domain;

namespace TaskFlow.Api.GraphQL.Types;

/// <summary>
/// Schema configuration for <see cref="User"/> wherever it surfaces in the graph
/// (<c>project.owner</c>, <c>workItem.assignee</c>, <c>comment.author</c>). Sensitive and noisy
/// members are removed so they can never appear in a query or an introspection result:
/// <list type="bullet">
///   <item><see cref="User.PasswordHash"/> — a secret; must never be exposed.</item>
///   <item><see cref="User.OwnedProjects"/> — a back-reference that would invite cycles and adds no value here.</item>
/// </list>
/// </summary>
public class UserType : ObjectType<User>
{
    protected override void Configure(IObjectTypeDescriptor<User> descriptor)
    {
        descriptor.Ignore(u => u.PasswordHash);
        descriptor.Ignore(u => u.OwnedProjects);
    }
}
