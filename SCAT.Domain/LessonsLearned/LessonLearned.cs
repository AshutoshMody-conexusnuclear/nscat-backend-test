using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SCAT.Domain
{
    public class LessonLearnedTag
    {
        public string Tag { get; set; }
    }

    public class LessonLearned
    {
        public int Id { get; set; }
        public string Text { get; set; }
        public bool Public { get; set; }
        public DateTime Timestamp { get; set; }
        public LessonLearnedTag Tag { get; set; }
        public Assessment OwnerAssessment { get; set; }
        public int OwnerAssessmentId { get; set; }
    }
}
