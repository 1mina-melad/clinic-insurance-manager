using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Clinic
{
    // The text menu used by the clinic staff
    public class Menu
    {
        private readonly DataStore store = new DataStore();
        private readonly BillingService billing = new BillingService();
        private ClinicData data;

        public void Run()
        {
            INotifier notifier = new ConsoleNotifier();

            try
            {
                data = store.Exists ? store.Load(notifier) : CreateStartData(notifier);
            }
            catch (ClinicException ex)
            {
                Console.WriteLine(ex.Message);
                return;
            }

            while (true)
            {
                Console.WriteLine();
                Console.WriteLine("1) List people      2) List appointments   3) Add patient");
                Console.WriteLine("4) Book             5) Emergency           6) Reschedule");
                Console.WriteLine("7) Cancel           8) Complete and notes  9) History and bill");
                Console.WriteLine("0) Save and exit");
                Console.Write("Choice: ");
                string choice = Console.ReadLine();

                try
                {
                    if (choice == null || choice == "0")
                    {
                        store.Save(data);
                        return;
                    }
                    Handle(choice);
                }
                catch (ClinicException ex)
                {
                    Console.WriteLine("Error: " + ex.Message);
                }
            }
        }

        private void Handle(string choice)
        {
            switch (choice)
            {
                case "1":
                    foreach (Doctor d in data.Doctors) Console.WriteLine(d);
                    foreach (Patient p in data.Patients) Console.WriteLine(p);
                    break;
                case "2":
                    foreach (Appointment a in data.Scheduler.GetAll()) Console.WriteLine(a);
                    break;
                case "3":
                    AddPatient();
                    break;
                case "4":
                    Book();
                    break;
                case "5":
                    Console.WriteLine(data.Scheduler.BookEmergency(AskDoctor(), AskPatient()));
                    break;
                case "6":
                    data.Scheduler.Reschedule(AskNumber("Appointment id"), AskDateTime(), AskRoom());
                    Console.WriteLine("Moved.");
                    break;
                case "7":
                    Console.WriteLine("Charge: " + data.Scheduler.Cancel(AskNumber("Appointment id")) + " EGP");
                    break;
                case "8":
                    Complete();
                    break;
                case "9":
                    ShowHistory();
                    break;
                default:
                    Console.WriteLine("Unknown choice.");
                    break;
            }
        }

        private void AddPatient()
        {
            string name = Ask("Name");
            string phone = Ask("Phone (11 digits)");
            DateTime birth = AskDate("Birth date (yyyy-MM-dd)", "yyyy-MM-dd");
            Gender gender = AskNumber("Gender (1 male, 2 female)") == 2 ? Gender.Female : Gender.Male;
            bool diabetic = Ask("Diabetic? (y/n)").ToLower() == "y";
            bool smoker = Ask("Smoker? (y/n)").ToLower() == "y";
            int company = AskNumber("Insurance (0 none, 1 MedCare, 2 HealthPlus)");

            InsurancePolicy policy = null;
            if (company == 1) policy = new MedCarePolicy();
            if (company == 2) policy = new HealthPlusPolicy();

            Patient patient = new Patient(name, phone, birth, gender, diabetic, smoker, policy);
            data.Patients.Add(patient);
            Console.WriteLine(patient);
        }

        private void Book()
        {
            int type = AskNumber("Type (1 first consultation, 2 follow-up)");
            if (type != 1 && type != 2) throw new InvalidInputException("Choose 1 or 2.");

            Doctor doctor = AskDoctor();
            Patient patient = AskPatient();
            Room room = AskRoom();
            DateTime start = AskDateTime();

            ScheduledAppointment a;
            if (type == 1) a = new FirstConsultation(doctor, patient, room, start);
            else a = new FollowUp(doctor, patient, room, start);

            data.Scheduler.Book(a);
            Console.WriteLine(a);
        }

        private void Complete()
        {
            Appointment a = data.Scheduler.GetById(AskNumber("Appointment id"));
            a.MarkAsCompleted();

            string notes = Ask("Notes (empty to skip)");
            if (notes != "") a.AddNotes(notes);

            Console.WriteLine("Patient pays " + billing.PatientShare(a) + " EGP, insurance pays " +
                billing.InsuranceShare(a) + " EGP.");
        }

        private void ShowHistory()
        {
            Patient patient = AskPatient();
            foreach (Appointment a in data.Scheduler.History(patient))
            {
                Console.WriteLine(a);
                if (a.Notes != "") Console.WriteLine("  Notes: " + a.Notes);
            }
            Console.WriteLine("Total due: " + billing.PatientTotal(patient, data.Scheduler.GetAll()) + " EGP");
        }

        // ---------- Input helpers ----------

        private string Ask(string label)
        {
            Console.Write(label + ": ");
            return (Console.ReadLine() ?? "").Trim();
        }

        private int AskNumber(string label)
        {
            int number;
            if (!int.TryParse(Ask(label), out number)) throw new InvalidInputException("Enter a number.");
            return number;
        }

        private DateTime AskDate(string label, string format)
        {
            DateTime value;
            if (!DateTime.TryParseExact(Ask(label), format, CultureInfo.InvariantCulture, DateTimeStyles.None, out value))
                throw new InvalidInputException("Wrong format, use " + format + ".");
            return value;
        }

        private DateTime AskDateTime()
        {
            return AskDate("Start (yyyy-MM-dd HH:mm)", "yyyy-MM-dd HH:mm");
        }

        private Doctor AskDoctor()
        {
            foreach (Doctor d in data.Doctors) Console.WriteLine(d);
            int id = AskNumber("Doctor id");
            return data.Doctors.FirstOrDefault(d => d.Id == id)
                ?? throw new NotFoundException("Doctor " + id + " was not found.");
        }

        private Patient AskPatient()
        {
            foreach (Patient p in data.Patients) Console.WriteLine(p);
            int id = AskNumber("Patient id");
            return data.Patients.FirstOrDefault(p => p.Id == id)
                ?? throw new NotFoundException("Patient " + id + " was not found.");
        }

        private Room AskRoom()
        {
            int number = AskNumber("Room number (1-" + data.Rooms.Length + ")");
            return data.Rooms.FirstOrDefault(r => r.Number == number)
                ?? throw new NotFoundException("Room " + number + " was not found.");
        }

        // Used the first time, when there is no data file yet
        private ClinicData CreateStartData(INotifier notifier)
        {
            ClinicData start = new ClinicData();
            start.Rooms = new Room[ClinicConfig.RoomCount];
            for (int i = 0; i < start.Rooms.Length; i++)
                start.Rooms[i] = new Room(i + 1);
            start.Scheduler = new Scheduler(notifier, start.Rooms);

            Doctor doctor = new Doctor("Ahmed Ali", "01000000001", new DateTime(1980, 5, 1), Gender.Male,
                Speciality.General, new WorkingShift(DayOfWeek.Sunday, TimeSpan.FromHours(9), TimeSpan.FromHours(17)));
            foreach (DayOfWeek day in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday })
                doctor.AddShift(new WorkingShift(day, TimeSpan.FromHours(9), TimeSpan.FromHours(17)));
            start.Doctors.Add(doctor);

            return start;
        }
    }
}
