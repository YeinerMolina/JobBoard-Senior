using System;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Data.SqlClient;
using System.Threading.Tasks;
using System.Threading;

namespace JobBoard.Data.UnitOfWork
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly AppDbContext _ctx;

        public UnitOfWork(AppDbContext ctx)
        {
            _ctx = ctx ?? throw new ArgumentNullException(nameof(ctx));

            _ctx.Configuration.LazyLoadingEnabled = false;
            _ctx.Configuration.ProxyCreationEnabled = false;
            _ctx.Configuration.AutoDetectChangesEnabled = true;
        }

        public int SaveChanges()
        {
            try
            {
                return _ctx.SaveChanges();
            }
            catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
            {
                throw new UniqueConstraintException(ex);
            }
        }

        public Task<int> SaveChangesAsync(CancellationToken ct = default(CancellationToken))
            => _ctx.SaveChangesAsync(ct);

        public IUnitOfWorkTransaction BeginTransaction() => new EfUnitOfWorkTransaction(_ctx);

        public void Dispose() => _ctx.Dispose();

        // 2601 y 2627 son los errores de SQL Server para un índice único y una restricción UNIQUE.
        private static bool IsUniqueConstraintViolation(DbUpdateException ex)
        {
            var sqlException = ex.GetBaseException() as SqlException;
            return sqlException != null && (sqlException.Number == 2601 || sqlException.Number == 2627);
        }
    }

    internal sealed class EfUnitOfWorkTransaction : IUnitOfWorkTransaction
    {
        private readonly DbContext _ctx;
        private readonly DbContextTransaction _tx;
        private bool _completed;

        public EfUnitOfWorkTransaction(DbContext ctx)
        {
            _ctx = ctx;
            _tx = _ctx.Database.BeginTransaction();
        }

        public void Commit()
        {
            _ctx.SaveChanges();
            _tx.Commit();
            _completed = true;
        }

        public void Rollback()
        {
            _tx.Rollback();
            _completed = true;
        }

        public void Dispose()
        {
            if (!_completed)
                _tx.Rollback();

            _tx.Dispose();
        }
    }
}
