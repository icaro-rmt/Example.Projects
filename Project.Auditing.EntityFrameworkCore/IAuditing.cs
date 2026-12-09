namespace Project.Auditing.EntityFrameworkCore;

/// <summary>
/// Marks an EF Core entity for automatic snapshots when saved through an audited context.
/// History uses the entity's mapped scalar columns and requires a single-column primary key
/// with a final value before saving.
/// </summary>
public interface IAuditing
{
}
