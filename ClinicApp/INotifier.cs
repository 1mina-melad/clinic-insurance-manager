namespace Clinic
{
    public interface INotifier
    {
        void Notify(Patient patient, string message);
    }
}
