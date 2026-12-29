namespace StoreSuiteSM.Domain.Interfaces;

public interface IUnitOfWorkTransaction : IAsyncDisposable
{
    Task CommitAsync();
}
