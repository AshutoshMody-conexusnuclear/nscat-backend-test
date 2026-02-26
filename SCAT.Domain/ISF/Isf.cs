using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace SCAT.Domain
{
    public class Isf
    {
        public int Id { get; set; }

        public string Name { get; set; }
        public List<IsfLevel1> Level1Elements { get; set; }
    }

    // Represents first level of ISF breakdown e.g. Trait
    public class IsfLevel1
    {
        public int Id { get; set; }
        [ForeignKey(nameof(Isf))]
        public int IsfId { get; set; }

        public string ShortName { get; set; }
        public string LongName { get; set; }

        public List<IsfLevel2> Level2Elements { get; set; }

    }

    public class IsfLevel2
    {
        public int Id { get; set; }

        [ForeignKey(nameof(IsfLevel1))]
        public int IsfLevel1Id { get; set; }

        public string ShortName { get; set; }
        public string LongName { get; set; }
    }
}
