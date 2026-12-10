namespace Preflight.Core.Access.Run.Interface;

public sealed record StepCommand(string Executable, IReadOnlyList<string> Arguments, string WorkingDirectory);
