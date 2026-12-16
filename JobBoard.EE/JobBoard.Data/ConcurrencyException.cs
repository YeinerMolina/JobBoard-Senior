using System;

namespace JobBoard.Data
{
    public class ConcurrencyException : Exception
    {
        public ConcurrencyException(Exception innerException)
            : base("El registro cambió o se eliminó después de leerlo.", innerException)
        {
        }
    }
}
