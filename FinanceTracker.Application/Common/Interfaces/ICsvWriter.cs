namespace FinanceTracker.Application.Common.Interfaces;

public interface ICsvWriter
{
    byte[] Write<T>(IEnumerable<T> records);
}