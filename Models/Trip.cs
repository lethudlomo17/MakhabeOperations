
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MakhabeOperations.Models
{
    public class Trip : IValidatableObject
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "Job")]
        public int JobId { get; set; }

        public Job? Job { get; set; }

        [Required]
        [Display(Name = "Vehicle")]
        public int VehicleId { get; set; }

        public Vehicle? Vehicle { get; set; }

        [Required]
        [StringLength(100)]
        [Display(Name = "Driver Name")]
        public string DriverName { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        [Display(Name = "Trip Type")]
        public string TripType { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Date)]
        [Display(Name = "Trip Date")]
        public DateTime TripDate { get; set; } = DateTime.Today;

        [Range(0, 9999999)]
        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Starting Odometer (km)")]
        public decimal StartingOdometer { get; set; }

        [Range(0, 9999999)]
        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Ending Odometer (km)")]
        public decimal EndingOdometer { get; set; }

        [Range(0, 1000)]
        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Rate Per Kilometre")]
        public decimal RatePerKm { get; set; } = 3.60m;

        [NotMapped]
        [Display(Name = "Distance Travelled (km)")]
        public decimal DistanceTravelled
        {
            get
            {
                return EndingOdometer - StartingOdometer;
            }
        }

        [NotMapped]
        [Display(Name = "Transportation Charge")]
        public decimal TransportationCharge
        {
            get
            {
                return Math.Round(
                    DistanceTravelled * RatePerKm,
                    2,
                    MidpointRounding.AwayFromZero
                );
            }
        }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public IEnumerable<ValidationResult> Validate(
            ValidationContext validationContext)
        {
            if (EndingOdometer < StartingOdometer)
            {
                yield return new ValidationResult(
                    "Ending odometer cannot be less than starting odometer.",
                    new[] { nameof(EndingOdometer) }
                );
            }
        }
    }
}
