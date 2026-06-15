namespace task3_frameworks.Tests;

internal sealed class EnvironmentVariableScope : IDisposable
{
    private readonly Dictionary<string, string?> _previousValues;

    private EnvironmentVariableScope(Dictionary<string, string?> previousValues)
    {
        _previousValues = previousValues;
    }

    public static EnvironmentVariableScope Set(IReadOnlyDictionary<string, string?> values)
    {
        var previousValues = values.Keys.ToDictionary(
            key => key,
            Environment.GetEnvironmentVariable);

        foreach (var (key, value) in values)
        {
            Environment.SetEnvironmentVariable(key, value);
        }

        return new EnvironmentVariableScope(previousValues);
    }

    public void Dispose()
    {
        foreach (var (key, value) in _previousValues)
        {
            Environment.SetEnvironmentVariable(key, value);
        }
    }
}
