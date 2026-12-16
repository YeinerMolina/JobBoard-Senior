using System;

namespace JobBoard.Data.UnitOfWork
{
    public class UniqueConstraintException : Exception
    {
        public UniqueConstraintException(Exception innerException)
            : base("El registro viola un índice único.", innerException)
        {
        }
    }
}
