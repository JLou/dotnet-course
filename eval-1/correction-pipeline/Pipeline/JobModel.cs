namespace Pipeline;

public class JobModel
{
    public required string Name { get; set; }

    public required List<string> Dependencies { get; set; }
}
