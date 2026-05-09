using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Wex.Cards.Domain.Entities;

[Table("PurchaseTransaction")]
public sealed class PurchaseTransaction
{
    public long Id { get; set; }

    public long CardId { get; set; }

    [MaxLength(500)]
    public string? Description { get; set; }

    public required DateTime TransactionDate { get; set; }

    [Precision(18, 2)]
    public required decimal Amount { get; set; }

    [MaxLength(10)]
    public required string Currency { get; set; }

    public DateTime CreatedOn { get; set; }

    public Card? Card { get; set; }
}
