using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MakhabeOperations.Models
{
    public class Job
    {
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        [Display(Name = "Job Reference")]
        public string JobReference { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        [Display(Name = "Funeral Parlour")]
        public string FuneralParlour { get; set; } = "Icebolethu";

        [Required]
        [StringLength(200)]
        [Display(Name = "Decoration Location")]
        public string Location { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Date)]
        [Display(Name = "Setup Date")]
        public DateTime SetupDate { get; set; } = DateTime.Today;

        [DataType(DataType.Date)]
        [Display(Name = "Collection Date")]
        public DateTime? CollectionDate { get; set; }

        [Required]
        [StringLength(100)]
        [Display(Name = "Decoration Type")]
        public string DecorationType { get; set; } = string.Empty;

        [Range(0, 1000000)]
        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Decoration Fee")]
        public decimal DecorationFee { get; set; }

        [Required]
        [StringLength(30)]
        public string Status { get; set; } = "Scheduled";

        [StringLength(500)]
        public string? Notes { get; set; }

        [StringLength(256)]
        [Display(Name = "Assigned Driver")]
        public string? AssignedDriver { get; set; }

        // Login names of the decorators, separated by commas
        [StringLength(1000)]
        [Display(Name = "Decorators")]
        public string? AssignedDecorators { get; set; }

        public DateTime? CompletedAt { get; set; }

        [StringLength(256)]
        public string? CompletedBy { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public ICollection<Trip> Trips { get; set; }
            = new List<Trip>();
    }
}