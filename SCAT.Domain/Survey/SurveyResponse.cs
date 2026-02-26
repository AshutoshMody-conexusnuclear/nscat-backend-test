using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace SCAT.Domain
{
    public class SurveyResponse
    {
        public int Id { get; set; }

        [ForeignKey(nameof(Survey))]
        public int SurveyId { get; set; }
        public Guid LinkGuid {get; set;}
        public int ElapsedTime { get; set; }
        public ThemeTaggable Comment { get; set; }
        public List<SurveyResponseElement> SurveyAnswers { get; set; }
    }

    public class SurveyResponseElement
    {
        public int Id { get; set; }

        [ForeignKey(nameof(SurveyElement))]
        public int SurveyElementId { get; set; }
        public SurveyElement SurveyElement { get; set; }

        public int ResponseValue { get; set; }

        public ThemeTaggable Comment { get; set; }
    }
}
