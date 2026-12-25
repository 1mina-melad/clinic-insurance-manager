using System;
using System.Collections.Generic;
using System.Text;

namespace Clinic
{
    // Our own exception classes.
    // All of them inherit from ClinicException, so the menu can catch every clinic error
    // with one "catch (ClinicException ex)" and show ex.Message to the user.

    // Parent of all our exceptions
    public class ClinicException : Exception
    {
        public ClinicException(string message) : base(message)
        {
        }
    }

    // Wrong value: empty name, null doctor, adding notes to a cancelled appointment, ...
    public class InvalidInputException : ClinicException
    {
        public InvalidInputException(string message) : base(message)
        {
        }
    }

    // Something with that id does not exist (for example, appointment #99)
    public class NotFoundException : ClinicException
    {
        public NotFoundException(string message) : base(message)
        {
        }
    }

    // The booking is not possible: doctor not working, doctor or room already booked,
    // booking in the past, no free room for an emergency, ...
    public class BookingConflictException : ClinicException
    {
        public BookingConflictException(string message) : base(message)
        {
        }
    }
}
