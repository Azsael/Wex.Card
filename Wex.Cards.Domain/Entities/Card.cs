using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Wex.Cards.Domain.Entities;

[Table("Card")]
public sealed class Card
{
    public long Id { get; set; }

    [Precision(18, 2)]
    public required decimal CreditLimit { get; set; }

    [MaxLength(10)]
    public required string Currency { get; set; }

    public DateTime CreatedOn { get; set; }

    public IList<PurchaseTransaction>? Transactions { get; set; }
}
