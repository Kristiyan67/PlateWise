using System;
using System.Collections.Generic;
using System.Text;

namespace PlateWise.Services.Exceptions
{
    public class ForbiddenOperationException : Exception
    {
        public ForbiddenOperationException(string message)
            : base(message)
        {
        }
    }
}
