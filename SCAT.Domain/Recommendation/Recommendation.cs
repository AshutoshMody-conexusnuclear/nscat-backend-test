using System.ComponentModel.DataAnnotations.Schema;

namespace SCAT.Domain
{
    public enum RecommendationFinding
    {
        Strength = 1,
        Weakness,
        NegativeObservation,
        PositiveObservation,
        GeneralObservation
    }

    public class Recommendation
    {
        public int Id { get; set; }
        public Assessment OwnerAssessment { get; set; }
        public int OwnerAssessmentId { get; set; }

        public string Title { get; set; }
        public string TeamCode { get; set; }

#nullable enable
        public RecommendationFinding? Finding { get; set; }
#nullable disable

        public string ProblemStatement { get; set; }
        public string OtherInsights { get; set; }
        public ThemeTaggable RecommendationText { get; set; }
        
        // Consequences is the term used by the client Recommendation worksheet.
        // It is encoded as a bit field in a string of '1', '0' characters
        // which correspond to checkboxes against behaviours related to ISF elements.
        public string Consequences { get; set; }

#nullable enable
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
