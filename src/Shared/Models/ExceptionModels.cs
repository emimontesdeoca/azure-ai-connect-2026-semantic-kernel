namespace Shared.Models;

public class ExceptionReport
{
    public string Message { get; set; } = string.Empty;
    public string StackTrace { get; set; } = string.Empty;
    public string ExceptionType { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public string UserContext { get; set; } = string.Empty;
    public Dictionary<string, string> AdditionalData { get; set; } = new();
}

public class ExceptionAnalysisResult
{
  public int SupportLevel { get; set; }
    public string Classification { get; set; } = string.Empty;
    public string Explanation { get; set; } = string.Empty;
    public bool RequiresAlert { get; set; }
    public string Severity { get; set; } = string.Empty;
}
