using System.Collections.Generic;

namespace SCAT.API.ViewModels.Observations
{
    public class ObservationSaveIn
    {
#nullable enable
        public int? ObservationId { get; set; }
        public int? ActivityId { get; set; }
#nullable disable
        public string TeamCode { get; set; }
        public string Summary { get; set; }
        public string Text { get; set; }
        public List<string> ThemeTags { get; set; }
        public string Rating { get; set; }

        public int IsfId { get; set; }
        public string IsfName { get; set; }
        public int IsfLevel1Id { get; set; }
        public string IsfLevel1ShortName { get; set; }
        public string IsfLevel1LongName { get; set; }
        public int IsfLevel2Id { get; set; }
        public string IsfLevel2ShortName { get; set; }
        public string IsfLevel2LongName { get; set; }
    }

    public class ObservationSaveOut
    {
        public int ActivityId { get; set; }
        public int ObservationId { get; set; }
    }

    public class ObservationOut
    {
        public int ActivityId { get; set; }
        public int ObservationId { get; set; }
        public string TeamCode { get; set; }
        public string Summary { get; set; }
        
        public string Text { get; set; }
        public List<string> ThemeTags { get; set; }
        
        public string Rating { get; set; }


        public int IsfId { get; set; }
        public string IsfName { get; set; }
        public int IsfLevel1Id { get; set; }
        public string IsfLevel1ShortName { get; set; }
        public string IsfLevel1LongName { get; set; }
        public int IsfLevel2Id { get; set; }
        public string IsfLevel2ShortName { get; set; }
        public string IsfLevel2LongName { get; set; }
    }
}
