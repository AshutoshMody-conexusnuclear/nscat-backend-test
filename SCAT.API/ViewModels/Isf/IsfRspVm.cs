using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SCAT.API.ViewModels
{
    public class IsfRspVm
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public List<IsfLevel1RspVm> Level1Elements { get; set; }
    }

    public class IsfLevel1RspVm
    {
        public int Id { get; set; }
        public string ShortName { get; set; }
        public string LongName { get; set; }
        public List<IsfLevel2RspVm> Level2Elements { get; set; }
    }

    public class IsfLevel2RspVm
    {
        public int Id { get; set; }
        public string ShortName { get; set; }
        public string LongName { get; set; }
    }
}
