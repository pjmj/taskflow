using TaskFlow.Domain;

namespace TaskFlow.Api.GraphQL.Types;

/// <summary>
/// Schema configuration for <see cref="Project"/>. The domain type calls the collection
/// <see cref="Project.WorkItems"/> (named to avoid clashing with <c>System.Threading.Tasks.Task</c>),
/// but the product — and the REST routes — call them "tasks". Expose the field as <c>tasks</c> so the
/// GraphQL schema reads the way users talk about the board.
/// </summary>
public class ProjectType : ObjectType<Project>
{
    protected override void Configure(IObjectTypeDescriptor<Project> descriptor)
    {
        descriptor.Field(p => p.WorkItems).Name("tasks");
    }
}
