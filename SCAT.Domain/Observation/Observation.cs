using System.ComponentModel.DataAnnotations.Schema;

namespace SCAT.Domain
{
    public class Observation
    {
        public int Id { get; set; }
        public string TeamCode { get; set; }
        public string Summary { get; set; }
        public ThemeTaggable Text { get; set; }

        public Assessment OwnerAssessment { get; set; }
        public int OwnerAssessmentId { get; set; }

#nullable enable
        public ActivityConstants.ThreePointScale? Rating { get; set; }

        [ForeignKey(nameof(Isf))]
        public int? IsfId { get; set; }
        public Isf? Isf { get; set; }

        [ForeignKey(nameof(IsfLevel1))]
        public int? IsfLevel1Id { get; set; }
        public IsfLevel1? IsfLevel1 { get; set; }

        [ForeignKey(nameof(IsfLevel2))]
        public int? IsfLevel2Id { get; set; }
        public IsfLevel2? IsfLevel2 { get; set; }
#nullable disable
    }
}
