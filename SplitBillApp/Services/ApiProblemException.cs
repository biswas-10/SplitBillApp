using SplitBillApp.Models;

namespace SplitBillApp.Services;

public sealed class ApiProblemException : Exception
{
    public ProblemDetailsDto Problem { get; }

    public ApiProblemException(ProblemDetailsDto problem)
        : base(problem.Detail ?? problem.Title ?? "An unexpected API error occurred.")
    {
        Problem = problem;
    }
}