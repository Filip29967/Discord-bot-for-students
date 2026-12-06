using System;
using System.Collections.Generic;
using System.Text;

namespace ProjektOI
{
    public class TimetableEntry
    {
        public string Name { get; set;} = string.Empty;
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set;}
        public string? RoomNumber {get; set; }
        public string? BuildingName { get; set; }
    }
}
