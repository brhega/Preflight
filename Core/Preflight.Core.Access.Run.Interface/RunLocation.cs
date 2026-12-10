namespace Preflight.Core.Access.Run.Interface;

public sealed record RunLocation(Guid Id, string Folder)
{
    public string Json => Path.Combine(Folder, "result.json");
    public string Report => Path.Combine(Folder, "report.html");
    public string StepFile(string id) => Path.Combine(Folder, "steps", id + ".json");
    public string Log(string id, string stream) => Path.Combine(Folder, "logs", id + "." + stream + ".txt");
    public string Evidence(string file) => Path.Combine(Folder, "evidence", file);
}
