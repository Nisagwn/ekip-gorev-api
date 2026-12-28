namespace EkipGorevApi.Domain;

public class SubTask(string title)
{
    public int Id { get; private set; }
    public int TaskItemId { get; private set; }
    public string Title { get; private set; } = title;
    public bool IsCompleted { get; private set; }

    public void Complete() => IsCompleted = true;
}
