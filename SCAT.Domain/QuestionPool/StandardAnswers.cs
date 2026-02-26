using System.ComponentModel.DataAnnotations.Schema;


namespace SCAT.Domain
{
    public class StandardAnswers
    {
        public int Id { get; set; }

        [ForeignKey(nameof(Utility))] 
        public Utility OwnerUtility { get; set; }

        public string Text { get; set; }
        public int Position { get; set; }
        public int Value { get; set; }
    }
}
