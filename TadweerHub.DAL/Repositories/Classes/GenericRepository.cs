using TadweerHub.DAL.Contexts;
using TadweerHub.DAL.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace TadweerHub.DAL.Repositories.Classes
{
    public class GenericRepository<T> : IGenericRepository<T> where T : class
    {
        protected readonly TadweerHubDbContext context;
        public GenericRepository(TadweerHubDbContext _context)
        {
            context = _context;
        }

        public async Task AddAsync(T entity)
        {
            await context.Set<T>().AddAsync(entity);
        }
        public void Add(T entity)
        {
            context.Set<T>().Add(entity);
        }

        public Task<List<T>> GetAllAsync()
        {
            return context.Set<T>().AsNoTracking().ToListAsync();
        }

        public void Delete(T entity)
        {
            context.Set<T>().Remove(entity);
        }

        public async Task<T?> GetByIdAsync(int id)
        {
            return await context.Set<T>().FindAsync(id);
        }

        public List<T> GetAll()
        {
            return context.Set<T>().ToList();
        }

        public Task SaveAsync()
        {
            return context.SaveChangesAsync();
        }

        public T? GetById(int id)
        {
            return context.Set<T>().Find(id);
        }

        public void Save()
        {
            context.SaveChanges();
        }

        public void Update(T entity)
        {
            context.Set<T>().Update(entity);
        }
    }
}
