using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SCAT.API.ViewModels.Isf
{
    #region ISF_ADD
    public class IsfAddReqVm
    {
        public string Name { get; set; }
        public List<IsfAddLevel1ReqVm> Level1Elements { get; set; }
    }

    public class IsfAddLevel1ReqVm
    {
        public string ShortName { get; set; }
        public string LongName { get; set; }
        public List<IsfAddLevel2ReqVm> Level2Elements { get; set; }
    }

    public class IsfAddLevel2ReqVm
    {
        public string ShortName { get; set; }
        public string LongName { get; set; }
    }
    #endregion

    #region ISF_UPDATE
    public class IsfUpdateReqVm
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public List<IsfUpdateLevel1ReqVm> Level1Elements { get; set; }
    }

    public class IsfUpdateLevel1ReqVm
    {
        public int Id { get; set; }
        public string ShortName { get; set; }
        public string LongName { get; set; }
        public List<IsfUpdateLevel2ReqVm> Level2Elements { get; set; }
    }

    public class IsfUpdateLevel2ReqVm
    {
        public int Id { get; set; }
        public string ShortName { get; set; }
        public string LongName { get; set; }
    }
    #endregion

}
