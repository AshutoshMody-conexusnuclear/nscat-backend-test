using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SCAT.API.ViewModels.Training
{
    public class TrainingSessionAddVm
    {
        public string Email { get; set; }
        public string Location { get; set; }
        public DateTime Date { get; set; }
        public string Role { get; set; }
    }

    public class TrainingSessionUpdateVm
    {
        public int Id { get; set; }
        public string Email { get; set; }
        public string Location { get; set; }
        public DateTime Date { get; set; }
        public string Role { get; set; }
    }

    public class TrainingSessionDeleteVm
    {
        public int Id { get; set; }
    }

    public class TrainingSessionOutVm
    {
        public int Id { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string Email { get; set; }
        public string Location { get; set; }
        public DateTime Date { get; set; }
        public string Role { get; set; }
    }
}
