using System;
using System.Collections.Generic;

namespace SCAT.API.ViewModels.LessonLearned
{
    public class LLSaveIn
    {
#nullable enable
        public int? LessonLearnedId { get; set; }
        public int? ActivityId { get; set; }
#nullable disable

        public string Text { get; set; }
        public bool Public { get; set; }
        public string Tag { get; set; }
    }

    public class LLSaveOut
    {
        public int ActivityId { get; set; }
        public int LessonLearnedId { get; set; }
    }

    public class LLRetrieveOut
    {
        public int ActivityId { get; set; }
        public bool ActivityLocked { get; set; }
        public int LessonLearnedId { get; set; }
        public string Text { get; set; }
        public bool Public { get; set; }
        public DateTime Timestamp { get; set; }
        public string Tag { get; set; }
    }

    public class LLReviewOut
    {
        public DateTime MinDate{ get; set; }
        public DateTime MaxDate { get; set; }

        public List<LLRetrieveOut> Lessons { get; set; }
    }
}
