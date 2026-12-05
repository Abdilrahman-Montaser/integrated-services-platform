using TadweerHub.DAL.Entities;

namespace TadweerHub.DAL.Repositories.Interfaces
{
    public interface ILotRepository : IGenericRepository<Lot>
    {
        Lot? GetByCode(string lotCode);
    }
}