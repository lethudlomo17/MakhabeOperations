using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MakhabeOperations.Models
{
    public class Invoice
    {
        public int Id { get; set; }

        [Required]
        [StringLength(30)]
        [Display(Name = "Invoice Number")]
        public string InvoiceNumber { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        [Display(Name = "Funeral Parlour")]
        public string FuneralParlour { get; set; } = string.Empty;

        [DataType(DataType.Date)]
        [Display(Name = "Billing Month")]
        public DateTime BillingMonth { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Total Distance (km)")]
        public decimal TotalKm { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Decoration Total")]
        public decimal DecorationTotal { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Transportation Total")]
        public decimal TransportTotal { get; set; }

        [NotMapped]
        public decimal Total
        {
            get { return DecorationTotal + TransportTotal; }
        }

        [Required]
        [StringLength(20)]
        public string Status { get; set; } = "Draft";

        public DateTime? SentDate { get; set; }
        public DateTime? PaidDate { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public ICollection<InvoiceLine> Lines { get; set; } = new List<InvoiceLine>();
    }

    public class InvoiceLine
    {
        public int Id { get; set; }

        public int InvoiceId { get; set; }
        public Invoice? Invoice { get; set; }

        public int JobId { get; set; }

        [StringLength(50)]
        public string JobReference { get; set; } = string.Empty;

        [StringLength(200)]
        public string Location { get; set; } = string.Empty;

        [StringLength(100)]
        public string DecorationType { get; set; } = string.Empty;

        [DataType(DataType.Date)]
        public DateTime SetupDate { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Kilometres { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal DecorationFee { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal TransportCharge { get; set; }

        [NotMapped]
        public decimal LineTotal
        {
            get { return DecorationFee + TransportCharge; }
        }
    }
}