using Microsoft.EntityFrameworkCore;

using SCAT.API.Services;
using SCAT.API.ViewModels.Isf;
using SCAT.Data;
using SCAT.Domain;

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SCAT.API.Repositories
{
    public interface IIsfRepo
    {
        public Task<List<Isf>> GetAll();
        public Task Add(Isf newIsf);
        public Task Update(IsfUpdateReqVm updateIsf);
    }

    public class IsfRepo : IIsfRepo
    {
        private readonly ScatDbContext dbContext;

        public IsfRepo(ScatDbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<List<Isf>> GetAll()
        {
            var result = await dbContext.Isf
                .Include(isf => isf.Level1Elements)
                    .ThenInclude(level1 => level1.Level2Elements)
                .ToListAsync();
            return result;
        }

        public async Task Add(Isf newIsf)
        {
            var dbIsf = await dbContext.Isf.FirstOrDefaultAsync(isf => isf.Name == newIsf.Name);
            if (dbIsf != null)
            {
                ScatException.Throw($"ISF {newIsf.Name} already exists", ScatException.ErrorCode.BadRequest);
            }

            Sanitize(newIsf);
            await dbContext.Isf.AddAsync(newIsf);
            await dbContext.SaveChangesAsync();
        }

        public async Task Update(IsfUpdateReqVm updateIsf)
        {
            var dbIsfByName = await dbContext.Isf.FirstOrDefaultAsync(isf => isf.Name == updateIsf.Name);

            var dbIsf = await dbContext.Isf
                .Include(isf => isf.Level1Elements)
                    .ThenInclude(level1 => level1.Level2Elements)
                .Where(isf => isf.Id == updateIsf.Id)
                .FirstOrDefaultAsync();

            if (dbIsf == null)
            {
                ScatException.Throw($"No such ISF id {updateIsf.Id}", ScatException.ErrorCode.BadRequest);
            }

            if (dbIsfByName != null && dbIsf.Id != dbIsfByName.Id)
            {
                ScatException.Throw($"Cannot rename ISF to {updateIsf.Name}. The name is already used.", ScatException.ErrorCode.BadRequest);
            }

            dbContext.Isf.Attach(dbIsf);

            dbIsf.Name = updateIsf.Name;

            if (updateIsf.Level1Elements != null) foreach(var updLevel1 in updateIsf.Level1Elements)
            {
                if (updLevel1.Id > 0)
                {
                    // Update existing Level 1 element
                    var dbLevel1 = dbIsf.Level1Elements
                        .Where(x => x.Id == updLevel1.Id)
                        .FirstOrDefault();
                    if (dbLevel1 == null)
                    {
                        ScatException.Throw($"No such ISF Level 1 ID {updLevel1.Id}", ScatException.ErrorCode.BadRequest);
                    }
                    dbLevel1.ShortName = updLevel1.ShortName;
                    dbLevel1.LongName = updLevel1.LongName;

                    // Update existing level 2 or add new level 2 elements to the existing level 1 element
                    if (updLevel1.Level2Elements != null) foreach( var updLevel2 in updLevel1.Level2Elements)
                    {
                        if (updLevel2.Id > 0)
                        {
                            // Update existing level 2
                            var dbLevel2 = dbLevel1.Level2Elements
                                .Where(x => x.Id == updLevel2.Id)
                                .FirstOrDefault();
                            if (dbLevel2 == null)
                            {
                                ScatException.Throw($"No such ISF Level 2 ID {updLevel2.Id}", ScatException.ErrorCode.BadRequest);
                            }
                            dbLevel2.ShortName = updLevel2.ShortName;
                            dbLevel2.LongName = updLevel2.LongName;
                        }
                        else
                        {
                            // Add new level 2 elements to the existing level 1 element
                            var newLevel2 = new IsfLevel2()
                            {
                                IsfLevel1Id = dbLevel1.Id,
                                ShortName = updLevel2.ShortName,
                                LongName = updLevel2.LongName
                            };
                            dbLevel1.Level2Elements.Add(newLevel2);
                        }
                    }
                }
                else
                {
                    // Add new level 1 element
                    IsfLevel1 newLevel1 = new()
                    {
                        IsfId = dbIsf.Id,
                        ShortName = updLevel1.ShortName,
                        LongName = updLevel1.LongName,
                    };

                    // Add new level 2 elements
                    if (updLevel1.Level2Elements != null && updLevel1.Level2Elements.Any())
                    {
                        newLevel1.Level2Elements = new();
                        if (updLevel1.Level2Elements != null) foreach(var updLevel2 in updLevel1.Level2Elements)
                        {
                            IsfLevel2 newLevel2 = new()
                            {
                                ShortName = updLevel2.ShortName,
                                LongName = updLevel2.LongName
                            };
                            newLevel1.Level2Elements.Add(newLevel2);
                        }
                    }

                    dbIsf.Level1Elements.Add(newLevel1);
                }
            }

            Sanitize(dbIsf);
            await dbContext.SaveChangesAsync();
        }

        private static void Sanitize(Isf isf)
        {
            NullifyEmptyStrings(isf);
            CheckRequiredElements(isf);
            CheckDuplicateElementNames(isf);
        }

        private static void NullifyEmptyStrings(Isf isf)
        {
            if (isf.Level1Elements != null) foreach (var level1 in isf.Level1Elements)
            {
                if (string.IsNullOrEmpty(level1.ShortName)) level1.ShortName = null;
                if (string.IsNullOrEmpty(level1.LongName)) level1.LongName = null;

                if (level1.Level2Elements != null) foreach (var level2 in level1.Level2Elements)
                {
                    if (string.IsNullOrEmpty(level2.ShortName)) level2.ShortName = null;
                    if (string.IsNullOrEmpty(level2.LongName)) level2.LongName = null;
                }
            }
        }

        private static void CheckRequiredElements(Isf isf)
        {
            if (string.IsNullOrEmpty(isf.Name))
            {
                ScatException.Throw("ISF name is missing", ScatException.ErrorCode.BadRequest);
            }

            if (isf.Level1Elements != null) foreach (var level1 in isf.Level1Elements)
            {
                if (string.IsNullOrEmpty(level1.LongName))
                {
                    ScatException.Throw("ISF level 1 long name is required.", 
                        ScatException.ErrorCode.BadRequest);
                }

                if (level1.Level2Elements != null) foreach (var level2 in level1.Level2Elements)
                {
                    if (string.IsNullOrEmpty(level2.LongName))
                    {
                        ScatException.Throw("ISF level 2 long name is required.", 
                            ScatException.ErrorCode.BadRequest);
                    }
                }
            }
        }

        private static void CheckDuplicateElementNames(Isf isf)
        {
            /* 
             * Within the ISF, there must not be duplicate level 1 long or level 1 short names.
             * Within a level 1 element there must not be duplicate level 2 long or level 2 short names.
             * This is because we use the IsfReverseLookup to get IDs from names, and we do that for 
             * the convenience of the UI code.
             */
            if (isf.Level1Elements != null)
            {
                HashSet<string> level1longNames = new();
                HashSet<string> level1shortNames = new();
                foreach (var level1Element in isf.Level1Elements)
                {
                    if (!string.IsNullOrEmpty(level1Element.LongName) && !level1longNames.Add(level1Element.LongName))
                    {
                        ScatException.Throw($"Duplicate level 1 long name {level1Element.LongName}",
                            ScatException.ErrorCode.BadRequest);
                    }
                    if (!string.IsNullOrEmpty(level1Element.ShortName) && !level1shortNames.Add(level1Element.ShortName))
                    {
                        ScatException.Throw($"Duplicate level 1 short name {level1Element.ShortName}",
                            ScatException.ErrorCode.BadRequest);
                    }

                    if (level1Element.Level2Elements != null)
                    {
                        HashSet<string> level2LongNames = new();
                        HashSet<string> level2ShortNames = new();
                        foreach (var level2Element in level1Element.Level2Elements)
                        {
                            if (!string.IsNullOrEmpty(level2Element.LongName) && !level2LongNames.Add(level2Element.LongName))
                            {
                                ScatException.Throw($"Duplicate level 2 long name {level2Element.LongName}",
                                    ScatException.ErrorCode.BadRequest);
                            }
                            if (!string.IsNullOrEmpty(level2Element.ShortName) && !level2ShortNames.Add(level2Element.ShortName))
                            {
                                ScatException.Throw($"Duplicate level 2 short name {level2Element.ShortName}",
                                    ScatException.ErrorCode.BadRequest);
                            }
                        }
                    }
                }
            }
        }

    }
}