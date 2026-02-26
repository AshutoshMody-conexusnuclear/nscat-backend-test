using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace SCAT.Domain
{

    public class Interview
    {
        public int Id { get; set; }

        public string Title { get; set; }

        public UserAccount Author { get; set; } 

        public Assessment OwnerAssessment { get; set; }

        public bool RunAsFocusGroup { get; set; }
        public List<InterviewElement> InterviewElement { get; set; } = new();
    }

    public class InterviewElement
    {
        public int Id { get; set; }

        [ForeignKey(nameof(Interview))]
        public int InterviewId { get; set; }

        public int PositionInInterview { get; set; }

        public QuestionPool QuestionPool { get; set; }


        // These ISF elements represent a potential remapping from those in the question pool
        // Interviews will contain demographic questions, which don't use ISF, so these are all nullable.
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
