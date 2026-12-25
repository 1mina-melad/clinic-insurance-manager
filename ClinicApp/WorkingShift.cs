using System;

namespace Clinic
{
    public class WorkingShift
    {
        public DayOfWeek Day { get; }
        public TimeSpan Start { get; }
        public TimeSpan End { get; }

        public WorkingShift(DayOfWeek day, TimeSpan start, TimeSpan end)
        {
            if (start >= end)
                throw new InvalidInputException("Start time must be before end time");

            Day = day;
            Start = start;
            End = end;
        }

        public bool Covers(DateTime start, DateTime end)
        {
            return start.DayOfWeek == Day
                && start.Date == end.Date
                && start < end
                && start.TimeOfDay >= Start
                && end.TimeOfDay <= End;
        }
    }
}