using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;

namespace TadweerHub.DAL.Repositories.Interfaces
{
    public interface IGenericRepository<T> where T : class
    {
        List<T> GetAll();
        Task<List<T>> GetAllAsync();
        T? GetById(int id);
        Task<T?> GetByIdAsync(int id);
        void Add(T entity);
        Task AddAsync(T entity);
        void Update(T entity);
        void Delete(T entity);
        void Save();
        Task SaveAsync();


    }
}
