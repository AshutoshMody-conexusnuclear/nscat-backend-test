using System.ComponentModel.DataAnnotations.Schema;

namespace SCAT.Domain
{
    public class Utility
    {
        // TODO if Name is not PK, then ensure duplicate names cannot be created
        public int Id { get; set; }
        public string ShortName { get; set; }
        public string LongName { get; set; }
#nullable enable
        [ForeignKey(nameof(Isf))]
        public int? IsfId { get; set; }
        public Isf? Isf { get; set; }
#nullable disable
        public string RatingNegativeLabel { get; set; }
        public string RatingNeutralLabel { get; set; }
        public string RatingPositiveLabel { get; set; }
    }
}
