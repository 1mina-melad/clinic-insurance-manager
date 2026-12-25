using System;
using System.Collections.Generic;
using System.Text;

namespace Clinic
{
    public interface IBillable
    {
        public decimal GetPrice();
    }
}
