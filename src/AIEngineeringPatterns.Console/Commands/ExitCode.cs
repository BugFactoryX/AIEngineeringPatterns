namespace AIEngineeringPatterns.Console.Commands;

internal enum ExitCode
{
    Success = 0,
    Failed = 1,
    InvalidInvocation = 2,
    AdmissionRejected = 3,
    Cancelled = 130
}
