using System.ComponentModel.DataAnnotations;

namespace API_aggregation.DTOs
{
    public class TravelRequest
    {
        [Required]
        [Range(-90, 90)]
        public double? Latitude { get; set; }

        [Required]
        [Range(-180, 180)]
        public double? Longitude { get; set; }

        [Required]
        [StringLength(2, MinimumLength = 2)]
        [RegularExpression(@"^[a-zA-Z]{2}$")]
        public string? CountryCode { get; set; }

        [Required]
        [StringLength(3, MinimumLength = 3)]
        [RegularExpression(@"^[a-zA-Z]{3}$")]
        public string? BaseCurrency { get; set; }

        [RegularExpression("(?i)^(Weather|Country|Currency)$")]
        public string? Category { get; set; }

        [RegularExpression("(?i)^(Category|ProviderName)$")]
        public string? SortBy { get; set; }

        [RegularExpression("(?i)^(Asc|Desc)$")]
        public string? SortDirection { get; set; }
    }
}
