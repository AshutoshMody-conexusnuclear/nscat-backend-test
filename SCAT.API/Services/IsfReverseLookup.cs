using SCAT.API.Repositories;
using SCAT.Domain;

using System.Collections.Generic;
using System.Threading.Tasks;

/*
 * To expedite front end development, we are allowing front end to specify ISF names instead of the 
 * primary key IDs. This is not ideal, but so it goes. 
 * The structure is tree-like and a linear search is used within the nodes because the count of 
 * elements is small and probably not worth dictionary overhead.
 */
namespace SCAT.API.Services
{
    public interface IIsfReverseLookup
    {
        public Task<int?> GetIsfNameId(int? isfId, string isfName);
        public Task<int?> GetIsfLevel1Id(int? isfId, string level1LongName, string level1ShortName);
        public Task<int?> GetIsfLevel2Id(int? isfId, int? isfLevel1Id, string level2LongName, string level2ShortName);
    }

    public class IsfReverseLookup : IIsfReverseLookup
    {
        private readonly IIsfRepo isfRepo;
        private List<Isf> rawList;

        public IsfReverseLookup(IIsfRepo isfRepo)
        {
            this.isfRepo = isfRepo;
        }

        public async Task<int?> GetIsfNameId(int? isfId, string isfName)
        {
            if (isfId != null && isfId != 0)
            {
                return isfId;
            }

            if (string.IsNullOrEmpty(isfName))
            {
                return null;
            }

            if (rawList == null) await Initialize();

            foreach (var isfItem in rawList)
            {
                if (isfItem.Name == isfName) return isfItem.Id;
            }
         
            ScatException.Throw($"No such ISF {isfName} ", ScatException.ErrorCode.BadRequest);
            return null;
        }
        
        public async Task<int?> GetIsfLevel1Id(int? isfId, string level1LongName, string level1ShortName)
        {
            if (isfId == null) return null;

            string levelName = level1LongName;
            bool useLongName = true;
            if (string.IsNullOrEmpty(level1LongName))
            {
                levelName = level1ShortName;
                useLongName = false;
            }

            if (string.IsNullOrEmpty(levelName))
            {
                return null;
            }
            
            if (rawList == null) await Initialize();

            foreach (var isfItem in rawList)
            {
                if (isfItem.Id == isfId)
                {
                    foreach (var level1 in isfItem.Level1Elements)
                    {
                        if (useLongName && level1.LongName == levelName
                            ||
                            !useLongName && level1.ShortName == levelName)
                        {
                            return level1.Id;
                        }
                    }
                    ScatException.Throw(string.Format($"No such ISF Level 1 {levelName} for ISF {isfItem.Name}"), 
                        ScatException.ErrorCode.BadRequest);
                }
            }
            ScatException.Throw(string.Format($"Bad ISF ID {isfId}"),
                ScatException.ErrorCode.BadRequest);
            return null;
        }

        public async Task<int?> GetIsfLevel2Id(int? isfId, int? isfLevel1Id, string level2LongName, string level2ShortName)
        {
            if (isfId == null) return null;
            if (isfLevel1Id == null) return null;

            string levelName = level2LongName;
            bool useLongName = true;
            if (string.IsNullOrEmpty(level2LongName))
            {
                levelName = level2ShortName;
                useLongName = false;
            }
            
            if (string.IsNullOrEmpty(levelName))
            {
                return null;
            }

            if (rawList == null) await Initialize();

            foreach (var isfItem in rawList)
            {
                if (isfItem.Id == isfId)
                {
                    foreach (var level1 in isfItem.Level1Elements)
                    {
                        if (level1.Id == isfLevel1Id)
                        {
                            foreach (var level2 in level1.Level2Elements)
                            {
                                if (useLongName && level2.LongName == levelName
                                    ||
                                    !useLongName && level2.ShortName == levelName)
                                {
                                    return level2.Id;
                                }
                            }
                            ScatException.Throw(
                                string.Format($"No such ISF Level 2 {levelName} for ISF {isfItem.Name} and Level 1 {level1.LongName}"),
                                ScatException.ErrorCode.BadRequest);
                        }
                    }
                    ScatException.Throw(string.Format($"Bad ISF Level 1ID {isfLevel1Id}"),
                        ScatException.ErrorCode.BadRequest);
                }
            }
            ScatException.Throw(string.Format($"Bad ISF ID {isfId}"),
                ScatException.ErrorCode.BadRequest);
            return null;
        }

        private async Task Initialize()
        {
            rawList = await isfRepo.GetAll();
            return;
        }
    }
}
