using System;

namespace Clinic
{
    public class ConsoleNotifier : INotifier
    {
        public void Notify(Patient patient, string message)
        {
            Console.WriteLine("SMS to " + patient.Name + " (" + patient.Phone + "): " + message);
        }
    }
}
