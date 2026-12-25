using System;
using System.Collections.Generic;
using System.Text;

namespace Clinic
{
    // Keeps all the appointments in an array and makes sure nobody is double booked.
    // Rules for every booking:
    //   1. the doctor must be working at that time
    //   2. the doctor cannot have two appointments at once
    //   3. a room cannot have two appointments at once
    public class Scheduler
    {
        // ---------- Fields ----------
        private Appointment[] appointments;   // all appointments (cancelled ones too)
        private int count;                    // how many places of the array are used
        private Room[] rooms;                 // the 4 clinic rooms
        private INotifier notifier;           // used to tell patients their visit was moved
        private Func<DateTime> clock;         // gives "now" (the tests pass a fixed time)

        // an empty array, used when there is nothing to ignore in a check
        private ScheduledAppointment[] none = new ScheduledAppointment[0];

        // ---------- Constructor ----------
        public Scheduler(INotifier notifier, Room[] rooms, Func<DateTime> clock = null)
        {
            if (notifier == null) throw new InvalidInputException("Notifier is required.");
            if (rooms == null || rooms.Length == 0) throw new InvalidInputException("Rooms are required.");

            this.notifier = notifier;
            this.rooms = rooms;
            this.clock = clock ?? (() => DateTime.Now);
            appointments = new Appointment[ClinicConfig.MaxAppointments];
            count = 0;
        }

        // DataStore calls this once for every appointment it reads from the file
        // (no checks, because these were already checked when they were booked)
        public void LoadAppointment(Appointment a)
        {
            AddToArray(a);
        }

        // ---------- Normal booking ----------
        public void Book(ScheduledAppointment a)
        {
            if (a == null) throw new InvalidInputException("Appointment is required.");
            if (a.Start <= clock()) throw new BookingConflictException("Cannot book in the past.");

            // throws an exception if there is a problem
            CheckClash(a.Doctor, a.Room, a.Start, a.End, none, 0);

            AddToArray(a);
        }

        // ---------- Emergency ----------
        // The patient is seen now. The doctor's normal appointments that are in the way
        // are pushed later, one after the other, and their patients are told.
        // First we only CHECK and plan (nothing changes). If everything is fine,
        // then we make the changes. So if there is a problem, the schedule stays the same.
        public EmergencyAppointment BookEmergency(Doctor doctor, Patient patient)
        {
            if (doctor == null) throw new InvalidInputException("Doctor is required.");
            if (patient == null) throw new InvalidInputException("Patient is required.");

            // The emergency starts now (without seconds)
            DateTime now = clock();
            DateTime start = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, 0);
            DateTime end = start.AddMinutes(ClinicConfig.EmergencyMinutes);

            if (!doctor.IsWorking(start, end))
                throw new BookingConflictException("Dr. " + doctor.Name + " is not working now.");

            // the doctor cannot take a second emergency (an emergency can never be moved)
            for (int i = 0; i < count; i++)
            {
                Appointment a = appointments[i];
                if (a is EmergencyAppointment && a.Doctor.Id == doctor.Id && Overlaps(a, start, end))
                    throw new BookingConflictException("Dr. " + doctor.Name + " is already with an emergency.");
            }

            // ----- Step 1: plan which appointments must move, and to what time -----
            // "cursor" = the first time the doctor is free again. It starts when the emergency ends.
            // Any appointment of the doctor between "start" and "cursor" is in the way:
            // it moves to the cursor, and then the cursor goes to the end of that appointment.
            ScheduledAppointment[] moved = new ScheduledAppointment[count];
            DateTime[] newStarts = new DateTime[count];
            int movedCount = 0;
            DateTime cursor = end;

            while (true)
            {
                ScheduledAppointment next = FindInTheWay(doctor, start, cursor, moved, movedCount);
                if (next == null) break;   // nothing else is in the way

                DateTime newEnd = cursor + next.Duration;
                if (!doctor.IsWorking(cursor, newEnd))
                    throw new BookingConflictException("Cannot move " + next.Patient.Name +
                        "'s appointment: Dr. " + doctor.Name + " stops working before " + newEnd.ToString("HH:mm") + ".");

                moved[movedCount] = next;
                newStarts[movedCount] = cursor;
                movedCount++;

                cursor = newEnd;
            }

            // ----- Step 2: check the rooms (moved appointments keep their room) -----
            for (int i = 0; i < movedCount; i++)
            {
                DateTime newEnd = newStarts[i] + moved[i].Duration;
                if (!RoomIsFree(moved[i].Room, newStarts[i], newEnd, moved, movedCount))
                    throw new BookingConflictException("Cannot move " + moved[i].Patient.Name +
                        "'s appointment: " + moved[i].Room + " is busy at " + newStarts[i].ToString("HH:mm") + ".");
            }

            // ----- Step 3: find a free room for the emergency -----
            Room emergencyRoom = null;
            for (int i = 0; i < rooms.Length; i++)
            {
                if (RoomIsFree(rooms[i], start, end, moved, movedCount))
                {
                    emergencyRoom = rooms[i];
                    break;
                }
            }
            if (emergencyRoom == null)
                throw new BookingConflictException("No free room for the emergency.");

            // ----- Step 4: everything is checked, now make the changes -----
            EmergencyAppointment emergency = new EmergencyAppointment(doctor, patient, emergencyRoom, start);
            AddToArray(emergency);

            for (int i = 0; i < movedCount; i++)
            {
                DateTime oldStart = moved[i].Start;
                moved[i].Reschedule(newStarts[i], moved[i].Room);

                notifier.Notify(moved[i].Patient, "Your appointment with Dr. " + doctor.Name +
                    " was moved from " + oldStart.ToString("yyyy-MM-dd HH:mm") +
                    " to " + newStarts[i].ToString("yyyy-MM-dd HH:mm") + " because of an emergency.");
            }

            return emergency;
        }

        // ---------- Reschedule and cancel ----------
        public void Reschedule(int appointmentId, DateTime newStart, Room newRoom)
        {
            ScheduledAppointment s = GetScheduled(appointmentId);

            if (newRoom == null) throw new InvalidInputException("Room is required.");
            if (newStart <= clock()) throw new BookingConflictException("Cannot move an appointment to the past.");

            // the appointment itself is ignored, so it does not clash with its old time
            ScheduledAppointment[] ignore = new ScheduledAppointment[1];
            ignore[0] = s;

            CheckClash(s.Doctor, newRoom, newStart, newStart + s.Duration, ignore, 1);

            s.Reschedule(newStart, newRoom);
        }

        // Returns the cancellation charge. The appointment stays in the array as "Cancelled".
        public decimal Cancel(int appointmentId)
        {
            ScheduledAppointment s = GetScheduled(appointmentId);
            return s.Cancel(clock());
        }

        // ---------- Search and history ----------
        // patientId = 0 means "any patient", doctorId = 0 means "any doctor",
        // date = DateTime.MinValue means "any date"
        public Appointment[] Search(int patientId, int doctorId, DateTime date)
        {
            // first count the matches, to know the size of the result array
            int matches = 0;
            for (int i = 0; i < count; i++)
            {
                if (SearchMatches(appointments[i], patientId, doctorId, date))
                    matches++;
            }

            // then fill the result array
            Appointment[] result = new Appointment[matches];
            int index = 0;
            for (int i = 0; i < count; i++)
            {
                if (SearchMatches(appointments[i], patientId, doctorId, date))
                {
                    result[index] = appointments[i];
                    index++;
                }
            }
            return result;
        }

        // All the visits of one patient (the doctor reads the Notes of each one)
        public Appointment[] History(Patient patient)
        {
            if (patient == null) throw new InvalidInputException("Patient is required.");

            int matches = 0;
            for (int i = 0; i < count; i++)
            {
                if (appointments[i].Patient.Id == patient.Id && appointments[i].Status != AppointmentStatus.Cancelled)
                    matches++;
            }

            Appointment[] result = new Appointment[matches];
            int index = 0;
            for (int i = 0; i < count; i++)
            {
                if (appointments[i].Patient.Id == patient.Id && appointments[i].Status != AppointmentStatus.Cancelled)
                {
                    result[index] = appointments[i];
                    index++;
                }
            }
            return result;
        }

        // ---------- Other public methods ----------
        public Appointment GetById(int id)
        {
            for (int i = 0; i < count; i++)
            {
                if (appointments[i].Id == id) return appointments[i];
            }
            throw new NotFoundException("Appointment #" + id + " was not found.");
        }

        // A copy of all the appointments (used by DataStore to save and by BillingService)
        public Appointment[] GetAll()
        {
            Appointment[] result = new Appointment[count];
            for (int i = 0; i < count; i++)
                result[i] = appointments[i];
            return result;
        }

        // ---------- Private helpers ----------

        private void AddToArray(Appointment a)
        {
            if (a == null) throw new InvalidInputException("Appointment is required.");
            if (count == appointments.Length) throw new InvalidInputException("The schedule is full.");

            appointments[count] = a;
            count++;
        }

        // Checks the 3 rules. Throws an exception with a clear message if one fails.
        // The first "ignoreCount" appointments of the "ignore" array are skipped.
        private void CheckClash(Doctor doctor, Room room, DateTime start, DateTime end,
                                ScheduledAppointment[] ignore, int ignoreCount)
        {
            // Rule 1: the doctor is working
            if (!doctor.IsWorking(start, end))
                throw new BookingConflictException("Dr. " + doctor.Name + " is not working " +
                    start.ToString("HH:mm") + "-" + end.ToString("HH:mm") + " on " + start.DayOfWeek + ".");

            for (int i = 0; i < count; i++)
            {
                Appointment other = appointments[i];

                if (IsInArray(ignore, ignoreCount, other)) continue;
                if (!Overlaps(other, start, end)) continue;

                // Rule 2: the doctor is free
                if (other.Doctor.Id == doctor.Id)
                    throw new BookingConflictException("Dr. " + doctor.Name + " is already booked " +
                        other.Start.ToString("HH:mm") + "-" + other.End.ToString("HH:mm") + ".");

                // Rule 3: the room is free
                if (other.Room.Id == room.Id)
                    throw new BookingConflictException(room + " is already booked " +
                        other.Start.ToString("HH:mm") + "-" + other.End.ToString("HH:mm") + ".");
            }
        }

        // True if no appointment (except the ignored ones) uses this room during start-end
        private bool RoomIsFree(Room room, DateTime start, DateTime end,
                                ScheduledAppointment[] ignore, int ignoreCount)
        {
            for (int i = 0; i < count; i++)
            {
                Appointment a = appointments[i];

                if (IsInArray(ignore, ignoreCount, a)) continue;
                if (a.Room.Id == room.Id && Overlaps(a, start, end))
                    return false;
            }
            return true;
        }

        // Finds the doctor's earliest booked appointment that is between "start" and "cursor"
        // and is not already in the "moved" array. Returns null if there is none.
        private ScheduledAppointment FindInTheWay(Doctor doctor, DateTime start, DateTime cursor,
                                                  ScheduledAppointment[] moved, int movedCount)
        {
            ScheduledAppointment best = null;

            for (int i = 0; i < count; i++)
            {
                ScheduledAppointment s = appointments[i] as ScheduledAppointment;   // null for an emergency

                if (s == null) continue;
                if (s.Doctor.Id != doctor.Id) continue;
                if (s.Status != AppointmentStatus.Booked) continue;
                if (IsInArray(moved, movedCount, s)) continue;
                if (s.End <= start || s.Start >= cursor) continue;   // not in the way

                if (best == null || s.Start < best.Start)
                    best = s;
            }
            return best;
        }

        // Is "a" one of the first "n" appointments of the array?
        private bool IsInArray(ScheduledAppointment[] array, int n, Appointment a)
        {
            for (int i = 0; i < n; i++)
            {
                if (array[i] == a) return true;
            }
            return false;
        }

        // Does appointment "a" overlap the time start-end? Cancelled ones never overlap.
        // Back-to-back (one ends exactly when the other starts) is OK.
        private bool Overlaps(Appointment a, DateTime start, DateTime end)
        {
            if (a.Status == AppointmentStatus.Cancelled) return false;
            return start < a.End && a.Start < end;
        }

        private bool SearchMatches(Appointment a, int patientId, int doctorId, DateTime date)
        {
            if (patientId != 0 && a.Patient.Id != patientId) return false;
            if (doctorId != 0 && a.Doctor.Id != doctorId) return false;
            if (date != DateTime.MinValue && a.Start.Date != date.Date) return false;
            return true;
        }

        // Finds an appointment by id and makes sure it is not an emergency
        private ScheduledAppointment GetScheduled(int id)
        {
            ScheduledAppointment s = GetById(id) as ScheduledAppointment;
            if (s == null)
                throw new InvalidInputException("Emergency appointments cannot be rescheduled or cancelled.");
            return s;
        }
    }
}
