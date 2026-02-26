using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SCAT.Data.Isf_Behaviors
{
    public class IsfBehaviors
    {
        public string IsfName { get; set; }
        public Dictionary<string, IsfSubitem> Subitems { get; set; }

        public class IsfSubitem
        {
            public string Title { get; set; }
            public string[] Behaviors { get; set; }
        }

        public static string[] GetBehaviors(string isfName, string attributeLongName)
        {
            return isfName switch
            {
                "INPO" => INPO_Behaviors.GetByAttribute(attributeLongName),
                _ => System.Array.Empty<string>(),
            };
        }
    }
}
