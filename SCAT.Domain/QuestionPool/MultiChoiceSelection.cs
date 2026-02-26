using System.ComponentModel.DataAnnotations;

namespace SCAT.Domain
{
    public class MultiChoiceSelection
    {
        public int Id { get; set; }

        [Required]
        public QuestionPool QuestionPool { get; set; }

        public string ChoiceText { get; set; }
        public int ChoiceValue { get; set; }

        public int ChoicePosition { get; set; }
    }
}
