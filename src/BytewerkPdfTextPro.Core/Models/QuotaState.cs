namespace BytewerkPdfTextPro.Core.Models;

public sealed record QuotaState(
    DateOnly Date,
    int Used,
    int Limit)
{
    public int Remaining => Math.Max(0, Limit - Used);
    public bool CanConvert => Used < Limit;
}

